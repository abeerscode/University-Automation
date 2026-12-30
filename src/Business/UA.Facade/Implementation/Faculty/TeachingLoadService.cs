using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Faculty;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Faculty;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Faculty;

/// <summary>FR-FAC-11. Everything is computed from the assignments; nothing is stored.</summary>
internal sealed class TeachingLoadService(
    IRepository<AcademicTerm> terms, IRepository<FacultyMember> teachers, IRepository<OfferingTeacher> assignments, IRepository<ExamDuty> duties,
    IRepository<ExamCommitteeMember> members, IRepository<InvigilationDuty> invigilations, Exporter exporter, IAccessService access, IClock clock)
    : ITeachingLoadService
{
    public async Task<TeachingLoadPageDto> SearchAsync(TeachingLoadRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.LoadView, cancellationToken);
        var published = await terms.Query().AsNoTracking().Where(t => t.PublishedAt != null).OrderByDescending(t => t.CalendarYear).ThenByDescending(t => t.SemesterNo)
            .ToListAsync(cancellationToken);
        List<OfferingTermDto> choices = [.. published.Select(t =>
        {
            var semester = AcademicCalendarRule.Semester(t.CalendarYear, t.SemesterNo);
            return new OfferingTermDto(t.Id, t.CalendarYear, t.SemesterNo, semester.Contains(clock.Today), clock.Today <= semester.End);
        })];
        var term = choices.Find(t => t.Id == request.TermId) ?? choices.Find(t => t.IsPresent) ?? choices.FirstOrDefault();
        if (term is null)
            return new TeachingLoadPageDto(choices, null, new PagedResult<TeachingLoadDto>([], 1, ListPaging.PageSize, 0), false);

        var all = await FindAsync(term, request, scope, cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, all.Count);
        var export = await access.FindScopeAsync(Permissions.LoadExport, cancellationToken);
        return new TeachingLoadPageDto(choices, term, new PagedResult<TeachingLoadDto>(
            [.. all.Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)], page, ListPaging.PageSize, all.Count),
            export.IsUniversityWide || export.DepartmentIds.Count > 0);
    }

    public async Task<FileDownload> ExportAsync(TeachingLoadRequest request, ExportFormat format, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.LoadView, cancellationToken);
        var scope = await access.RequireAsync(Permissions.LoadExport, cancellationToken);
        var row = await terms.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == request.TermId && t.PublishedAt != null, cancellationToken)
            ?? throw new NotFoundException("This semester has no published academic calendar. Choose one from the list.");
        var all = await FindAsync(new OfferingTermDto(row.Id, row.CalendarYear, row.SemesterNo, false, false), request, scope, cancellationToken);
        await exporter.CheckAsync(Permissions.LoadExport, request.DepartmentId is { } asked && scope.Covers(asked) ? asked
            : scope.IsUniversityWide ? null : scope.DepartmentIds.Cast<int?>().FirstOrDefault(), format, all.Count, cancellationToken);

        var filters = string.Create(CultureInfo.InvariantCulture, $"Semester: {row.CalendarYear}, Semester {row.SemesterNo}")
            + (all.Count > 0 && request.DepartmentId is not null ? $". Department: {all[0].DepartmentCode}" : "")
            + (string.IsNullOrWhiteSpace(request.Text) ? "" : $". Name: {request.Text.Trim()}");
        var table = new ExportTable("Teaching load", "teaching-load", [filters, exporter.ExportedOn()],
            [
                new ExportColumn("Teacher"), new ExportColumn("Department"), new ExportColumn("Offerings"), new ExportColumn("Credits", ExportColumnKind.Number),
                new ExportColumn("Without credits"), new ExportColumn("Examination duties")
            ],
            [
                .. all.Select(t => (IReadOnlyList<object?>)
                [
                    t.Name, t.DepartmentCode, string.Join("; ", t.Offerings.Select(o => $"{o.CourseCode} {o.Batch} {o.SectionName}")), t.Credits,
                    string.Join("; ", t.Replaced), string.Join("; ", t.ExaminationDuties)
                ])
            ]);
        return await exporter.WriteAsync(table, format, ModuleCodes.Faculty, ReportCodes.TeachingLoad, filters, hasPersonalData: true, cancellationToken);
    }

    private async Task<List<TeachingLoadDto>> FindAsync(OfferingTermDto term, TeachingLoadRequest request, AccessScopeDto scope, CancellationToken cancellationToken)
    {
        var (wide, own) = (scope.IsUniversityWide, scope.DepartmentIds.ToList());
        var end = AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo).End;
        var taught = await assignments.Query().AsNoTracking().Where(a => a.Offering.AcademicTermId == term.Id && a.Offering.Status == OfferingStatus.Active)
            .Select(a => new Taught(a.OfferingId, a.FacultyId, a.AssignedAt, a.EndedAt, a.Offering.CurriculumCourse.Course.Code, a.Offering.CurriculumCourse.Credits,
                a.Offering.CurriculumCourse.DurationSemesters, a.Offering.Section.Batch.Program.Code, a.Offering.Section.Batch.AdmissionYear, a.Offering.Section.Name,
                a.Offering.Section.Batch.Program.DepartmentId)).ToListAsync(cancellationToken);
        var shares = taught.Where(t => TeachingLoadRule.Counts(t.AssignedAt, t.EndedAt, end)).GroupBy(t => t.OfferingId).ToDictionary(g => g.Key, g => g.Count());
        var examinations = await FindDutiesAsync(term.Id, cancellationToken);

        var text = request.Text?.Trim() ?? "";
        var people = await teachers.Query().AsNoTracking().Where(t => (request.DepartmentId == null || t.DepartmentId == request.DepartmentId)
                && (text == "" || t.Employee.NameEnglish.Contains(text) || t.Employee.EmployeeReference.Contains(text)))
            .OrderBy(t => t.Department.Code).ThenBy(t => t.Employee.NameEnglish)
            .Select(t => new { t.Id, t.Employee.NameEnglish, t.Designation, t.DepartmentId, t.Department.Code, Teaches = t.IsActive && t.Employee.Status != EmployeeStatus.Left })
            .ToListAsync(cancellationToken);
        List<TeachingLoadDto> result = [];
        foreach (var person in people)
        {
            var seesAll = wide || own.Contains(person.DepartmentId);
            var rows = taught.Where(t => t.FacultyId == person.Id && (seesAll || own.Contains(t.DepartmentId))).OrderBy(t => t.CourseCode, StringComparer.Ordinal)
                .ThenBy(t => t.Section, StringComparer.Ordinal).ToList();
            List<string> work = [.. examinations.Where(d => d.FacultyId == person.Id && (seesAll || own.Contains(d.DepartmentId))).GroupBy(d => d.Name)
                .Select(g => g.Count() == 1 ? g.Key : $"{g.Key} ({g.Count()})")];
            if (rows.Count == 0 && work.Count == 0 && !(seesAll && person.Teaches))
                continue;
            List<LoadLineDto> lines = [.. rows.Where(t => TeachingLoadRule.Counts(t.AssignedAt, t.EndedAt, end)).Select(t => new LoadLineDto(
                t.CourseCode, string.Create(CultureInfo.InvariantCulture, $"{t.Program} {t.AdmissionYear}"), t.Section, t.Credits, shares[t.OfferingId],
                TeachingLoadRule.Share(t.Credits, t.Duration, shares[t.OfferingId])))];
            result.Add(new TeachingLoadDto(person.Id, person.NameEnglish, person.Designation.ToString(), person.Code, lines.Sum(l => l.Credits), lines,
                [.. rows.Where(t => !TeachingLoadRule.Counts(t.AssignedAt, t.EndedAt, end)).Select(Handed)], work));
        }

        return result;
    }

    /// <summary>
    /// The duties of the examinations of the semester. An ended duty was handed to somebody else and does not count. The supervisors and boards of
    /// projects belong to a student and not to a semester: they come with FR-EXM-15.
    /// </summary>
    private async Task<List<Duty>> FindDutiesAsync(int termId, CancellationToken cancellationToken)
    {
        var seats = await members.Query().AsNoTracking().Where(m => m.EndedAt == null && m.FacultyId != null && m.ExamCommittee.AcademicTermId == termId)
            .Select(m => new { FacultyId = m.FacultyId!.Value, m.ExamCommittee.Batch.Program.DepartmentId, m.MemberRole }).ToListAsync(cancellationToken);
        var given = await duties.Query().AsNoTracking().Where(d => d.EndedAt == null && d.FacultyId != null && d.ExamCommittee.AcademicTermId == termId)
            .Select(d => new { FacultyId = d.FacultyId!.Value, d.ExamCommittee.Batch.Program.DepartmentId, d.DutyType }).ToListAsync(cancellationToken);
        var watched = await invigilations.Query().AsNoTracking().Where(i => i.EndedAt == null && i.ExamHall.ReleasedAt == null
                && i.ExamHall.ExamSlot.ExamEvent.AcademicTermId == termId)
            .Select(i => new { i.FacultyId, i.Faculty.DepartmentId }).ToListAsync(cancellationToken);
        return
        [
            .. seats.Select(s => new Duty(s.FacultyId, s.DepartmentId, s.MemberRole == CommitteeRole.Chairman ? "Committee chairman" : "Committee member")),
            .. given.Select(d => new Duty(d.FacultyId, d.DepartmentId, NameOf(d.DutyType))),
            .. watched.Select(w => new Duty(w.FacultyId, w.DepartmentId, "Invigilator"))
        ];
    }

    private static string NameOf(ExamDutyType type) => type switch
    {
        ExamDutyType.QuestionSetter => "Question setter",
        ExamDutyType.FirstExaminer => "First examiner",
        ExamDutyType.SecondExaminer => "Second examiner",
        ExamDutyType.ThirdExaminer => "Third examiner",
        ExamDutyType.VivaExaminer => "Viva examiner",
        _ => type.ToString()
    };

    /// <summary>An assignment without credits: handed over before the semester ended, or taken over after it to complete the marks.</summary>
    private static string Handed(Taught row) => string.Create(CultureInfo.InvariantCulture, $"{row.CourseCode}, {row.Program} {row.AdmissionYear} {row.Section}, ")
        + (row.EndedAt is { } ended ? string.Create(CultureInfo.InvariantCulture, $"{row.AssignedAt:d MMM yyyy} to {ended:d MMM yyyy}")
            : string.Create(CultureInfo.InvariantCulture, $"taken over on {row.AssignedAt:d MMM yyyy}, after the semester"));

    private sealed record Taught(int OfferingId, int FacultyId, DateTimeOffset AssignedAt, DateTimeOffset? EndedAt, string CourseCode, decimal Credits, byte Duration,
        string Program, short AdmissionYear, string Section, int DepartmentId);

    private sealed record Duty(int FacultyId, int DepartmentId, string Name);
}
