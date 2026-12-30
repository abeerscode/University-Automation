using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Academics;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>FR-ACA-08, FR-ACA-09. Who is unregistered is computed at every request and never stored.</summary>
internal sealed class RegistrationService(
    IRepository<Registration> registrations, IRepository<AcademicTerm> terms, IRepository<Student> students, IRepository<Due> dues, IRepository<BackgroundJob> jobs, Exporter exporter,
    IAccessService access, AuditContext auditContext, IClock clock, IUnitOfWork unitOfWork) : IRegistrationService
{
    public async Task<RegistrationPageDto> SearchAsync(RegistrationSearchRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.RegistrationView, cancellationToken);
        var published = await terms.Query().AsNoTracking().Include(t => t.Events).Where(t => t.PublishedAt != null)
            .OrderByDescending(t => t.CalendarYear).ThenByDescending(t => t.SemesterNo).ToListAsync(cancellationToken);
        List<OfferingTermDto> choices = [.. published.Select(t =>
        {
            var semester = AcademicCalendarRule.Semester(t.CalendarYear, t.SemesterNo);
            return new OfferingTermDto(t.Id, t.CalendarYear, t.SemesterNo, semester.Contains(clock.Today), clock.Today <= semester.End);
        })];
        var term = choices.Find(t => t.Id == request.TermId) ?? choices.Find(t => t.IsPresent) ?? choices.FirstOrDefault();
        if (term is null)
            return new RegistrationPageDto(choices, null, null, new Dictionary<string, int>(), new PagedResult<RegistrationListItemDto>([], 1, ListPaging.PageSize, 0), false, false);

        var window = RegistrationBook.WindowOf(published.Single(t => t.Id == term.Id));
        var all = await FindAsync(term, window, request, scope, cancellationToken);
        var counts = all.GroupBy(r => r.State).ToDictionary(g => g.Key, g => g.Count());
        var shown = OfState(all, request.State);
        var page = ListPaging.PageFor(request.PageNumber, shown.Count);
        var phase = window is null ? RegistrationPhase.Ahead : RegistrationRule.PhaseOn(window, clock.Today);
        var export = await access.FindScopeAsync(Permissions.RegistrationExport, cancellationToken);
        var mayOpen = term.IsPresent && phase is not (RegistrationPhase.Ahead or RegistrationPhase.Closed)
            && (await access.FindScopeAsync(Permissions.RegistrationManage, cancellationToken)).IsUniversityWide;
        var job = mayOpen ? await FindJobAsync(cancellationToken) : null;
        return new RegistrationPageDto(
            choices, term, window is null ? null : ToDto(window, phase), counts,
            new PagedResult<RegistrationListItemDto>([.. shown.Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)], page, ListPaging.PageSize, shown.Count),
            mayOpen && job?.Status is not ("Queued" or "Running"), export.IsUniversityWide || export.DepartmentIds.Count > 0, job);
    }

    /// <summary>The newest job, unless all went well: then there is nothing to tell.</summary>
    private async Task<OpeningJobDto?> FindJobAsync(CancellationToken cancellationToken)
    {
        var job = await jobs.Query().AsNoTracking().Where(j => j.JobType == RegistrationOpeningService.JobType).OrderByDescending(j => j.Id).FirstOrDefaultAsync(cancellationToken);
        return job is null || (job.Status == JobStatus.Completed && job.ErrorMessage is null) ? null
            : new OpeningJobDto(job.Status.ToString(), (int)job.ProgressPercent, job.CreatedAt, job.ErrorMessage);
    }

    public async Task<RegistrationDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.RegistrationView, cancellationToken);
        var row = await registrations.Query().WithCourses().Include(r => r.Student).Include(r => r.AcademicTerm).ThenInclude(t => t.Events)
            .Include(r => r.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program).SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("This registration does not exist. Choose one from the list.");
        var batch = row.Section.Batch;
        if (!scope.Covers(batch.Program.DepartmentId))
            throw new AccessDeniedException("This student belongs to a department outside your roles.");
        var window = RegistrationBook.WindowOf(row.AcademicTerm);
        var isClosed = window is null || RegistrationRule.PhaseOn(window, clock.Today) == RegistrationPhase.Closed;
        var at = BatchRule.SemesterOf(batch.AdmissionYear, AcademicCalendarRule.Semester(row.AcademicTerm.CalendarYear, row.AcademicTerm.SemesterNo).Start);
        return new RegistrationDto(
            row.Id, row.AcademicTermId, row.AcademicTerm.CalendarYear, row.AcademicTerm.SemesterNo, row.StudentId, row.Student.NameEnglish, batch.Program.Code, batch.AdmissionYear,
            row.Section.Name, at?.YearNo, at?.SemesterNo, RegistrationRule.StateOf(row.Status, isClosed), row.SubmittedAt, row.IsLate, row.ConfirmedAt, row.CancelledAt,
            row.CancellationReason, row.Status == RegistrationStatus.Submitted ? await WaitsForAsync(row, cancellationToken) : null, CoursesOf(row, withEnded: true));
    }

    public async Task RequestOpeningAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.RegistrationManage, null, cancellationToken);
        var (year, semesterNo) = (clock.Today.Year, clock.Today.Month <= 6 ? 1 : 2);
        var term = await terms.Query().AsNoTracking().Include(t => t.Events)
            .SingleOrDefaultAsync(t => t.CalendarYear == year && t.SemesterNo == semesterNo && t.PublishedAt != null, cancellationToken);
        if (term is null || RegistrationBook.WindowOf(term) is not { } window
            || RegistrationRule.PhaseOn(window, clock.Today) is RegistrationPhase.Ahead or RegistrationPhase.Closed)
            throw new BusinessRuleException(RegistrationRule.RuleId, "Registrations are opened from the first registration day to the last one. Today is not between them; look at the academic calendar.");
        if (await jobs.Query().AnyAsync(j => j.JobType == RegistrationOpeningService.JobType && (j.Status == JobStatus.Queued || j.Status == JobStatus.Running), cancellationToken))
            throw new BusinessRuleException(RegistrationRule.RuleId, "The registrations are being opened already. Wait until that is completed.");
        await jobs.AddAsync(RegistrationOpeningService.NewJob(auditContext.ActingAppointmentId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<FileDownload> ExportAsync(RegistrationSearchRequest request, ExportFormat format, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.RegistrationView, cancellationToken);
        var scope = await access.RequireAsync(Permissions.RegistrationExport, cancellationToken);
        var row = await terms.Query().AsNoTracking().Include(t => t.Events).SingleOrDefaultAsync(t => t.Id == request.TermId && t.PublishedAt != null, cancellationToken)
            ?? throw new NotFoundException("This semester has no published academic calendar. Choose one from the list.");
        var semester = AcademicCalendarRule.Semester(row.CalendarYear, row.SemesterNo);
        var all = OfState(await FindAsync(new OfferingTermDto(row.Id, row.CalendarYear, row.SemesterNo, semester.Contains(clock.Today), false), RegistrationBook.WindowOf(row), request, scope,
            cancellationToken), request.State);
        await exporter.CheckAsync(Permissions.RegistrationExport, request.DepartmentId is { } asked && scope.Covers(asked) ? asked
            : scope.IsUniversityWide ? null : scope.DepartmentIds.Cast<int?>().FirstOrDefault(), format, all.Count, cancellationToken);

        var filters = string.Create(CultureInfo.InvariantCulture, $"Semester: {row.CalendarYear}, Semester {row.SemesterNo}")
            + (request.DepartmentId is not null && all.Count > 0 ? $". Program: {all[0].ProgramCode}" : "")
            + (request.AdmissionYear is { } batch ? string.Create(CultureInfo.InvariantCulture, $". Batch: {batch}") : "")
            + (string.IsNullOrWhiteSpace(request.Section) ? "" : $". Section: {request.Section.Trim()}")
            + (string.IsNullOrWhiteSpace(request.State) ? "" : $". State: {TextOf(request.State)}")
            + (string.IsNullOrWhiteSpace(request.Text) ? "" : $". Student: {request.Text.Trim()}");
        var table = new ExportTable("Registrations", "registrations", [filters, exporter.ExportedOn()],
            [
                new ExportColumn("Student ID"), new ExportColumn("Name"), new ExportColumn("Program"), new ExportColumn("Batch"), new ExportColumn("Section"),
                new ExportColumn("State"), new ExportColumn("Courses", ExportColumnKind.Number), new ExportColumn("Late")
            ],
            [
                .. all.Select(r => (IReadOnlyList<object?>)
                [
                    r.StudentId, r.StudentName, r.ProgramCode, r.AdmissionYear.ToString(CultureInfo.InvariantCulture), r.SectionName, TextOf(r.State), r.Courses, r.IsLate ? "Yes" : "No"
                ])
            ]);
        return await exporter.WriteAsync(table, format, ModuleCodes.Academics, ReportCodes.Registrations, filters, hasPersonalData: true, cancellationToken);
    }

    public static RegistrationWindowDto ToDto(RegistrationWindow window, RegistrationPhase phase) =>
        new(window.Open.Start, window.Open.End, window.Late.Start, window.Late.End, window.LastDay, phase.ToString());

    /// <param name="registration">Read with <see cref="RegistrationQueries.WithCourses"/>.</param>
    public static IReadOnlyList<RegisteredCourseDto> CoursesOf(Registration registration, bool withEnded) =>
        [.. registration.Courses.Where(c => withEnded || c.RemovedAt is null).OrderBy(c => c.RemovedAt is null ? 0 : 1).ThenBy(c => c.Offering.CurriculumCourse.Course.Code, StringComparer.Ordinal)
            .Select(c => new RegisteredCourseDto(c.Offering.CurriculumCourse.Course.Code, c.Offering.CurriculumCourse.Title, c.Offering.CurriculumCourse.CourseType.ToString(),
                c.Offering.CurriculumCourse.Credits, c.RemovedAt, c.RemovalReason))];

    private async Task<string> WaitsForAsync(Registration row, CancellationToken cancellationToken)
    {
        var (today, studentId, fee, fine) = (clock.Today, row.StudentId, row.SemesterFeeDueId, row.LateFineDueId);
        var open = await dues.Query().Where(d => d.LedgerAccount.StudentId == studentId && d.Status == DueStatus.Open).Select(d => new { d.Id, d.DueDate }).ToListAsync(cancellationToken);
        var waitsForOwn = open.Exists(d => d.Id == fee || d.Id == fine);
        var isBlocked = open.Exists(d => d.Id != fee && d.Id != fine && d.DueDate < today);
        return waitsForOwn && isBlocked ? "The dues of this registration and overdue dues from before"
            : waitsForOwn ? "The dues of this registration" : isBlocked ? "Overdue dues from before" : "The next change of the ledger";
    }

    private async Task<List<RegistrationListItemDto>> FindAsync(
        OfferingTermDto term, RegistrationWindow? window, RegistrationSearchRequest request, AccessScopeDto scope, CancellationToken cancellationToken)
    {
        var (wide, own, termId) = (scope.IsUniversityWide, scope.DepartmentIds.ToList(), term.Id);
        var (departmentId, year) = (request.DepartmentId, request.AdmissionYear);
        var (section, text) = (request.Section?.Trim() ?? "", request.Text?.Trim() ?? "");
        var phase = window is null ? RegistrationPhase.Closed : RegistrationRule.PhaseOn(window, clock.Today);
        var isClosed = phase == RegistrationPhase.Closed;

        var rows = await registrations.Query().Where(r => r.AcademicTermId == termId
                && (wide || own.Contains(r.Section.Batch.Program.DepartmentId)) && (departmentId == null || r.Section.Batch.Program.DepartmentId == departmentId)
                && (year == null || r.Section.Batch.AdmissionYear == year) && (section == "" || r.Section.Name == section)
                && (text == "" || r.StudentId.Contains(text) || r.Student.NameEnglish.Contains(text)))
            .Select(r => new
            {
                r.Id, r.StudentId, r.Student.NameEnglish, r.Section.Batch.Program.Code, r.Section.Batch.AdmissionYear, r.Section.Name, r.Status, r.SubmittedAt, r.IsLate, r.ConfirmedAt,
                Courses = r.Courses.Count(c => c.RemovedAt == null)
            }).ToListAsync(cancellationToken);
        var missing = !term.IsPresent || phase == RegistrationPhase.Ahead ? [] : await students.Query().Where(s => s.Status == StudentStatus.Active
                && !registrations.Query().Any(r => r.StudentId == s.StudentId && r.AcademicTermId == termId && r.Status != RegistrationStatus.Cancelled)
                && (wide || own.Contains(s.Section.Batch.Program.DepartmentId)) && (departmentId == null || s.Section.Batch.Program.DepartmentId == departmentId)
                && (year == null || s.Section.Batch.AdmissionYear == year) && (section == "" || s.Section.Name == section)
                && (text == "" || s.StudentId.Contains(text) || s.NameEnglish.Contains(text)))
            .Select(s => new { s.StudentId, s.NameEnglish, s.Section.Batch.Program.Code, s.Section.Batch.AdmissionYear, s.Section.Name }).ToListAsync(cancellationToken);
        var start = AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo).Start;
        missing = [.. missing.Where(s => BatchRule.SemesterOf(s.AdmissionYear, start) is not null)];

        // A cancelled registration is shown only while nothing newer stands for the student.
        var replaced = missing.Select(m => m.StudentId).Concat(rows.Where(r => r.Status != RegistrationStatus.Cancelled).Select(r => r.StudentId)).ToHashSet();
        return
        [
            .. rows.Where(r => r.Status != RegistrationStatus.Cancelled || !replaced.Contains(r.StudentId)).Select(r => new RegistrationListItemDto(
                    r.Id, r.StudentId, r.NameEnglish, r.Code, r.AdmissionYear, r.Name, RegistrationRule.StateOf(r.Status, isClosed), r.Courses, r.SubmittedAt, r.IsLate, r.ConfirmedAt))
                .Concat(missing.Select(m => new RegistrationListItemDto(
                    null, m.StudentId, m.NameEnglish, m.Code, m.AdmissionYear, m.Name, RegistrationRule.StateOf(null, isClosed), 0, null, false, null)))
                .OrderBy(r => r.StudentId, StringComparer.Ordinal)
        ];
    }

    private static List<RegistrationListItemDto> OfState(List<RegistrationListItemDto> all, string? state) =>
        string.IsNullOrWhiteSpace(state) ? all : [.. all.Where(r => r.State == state)];

    private static string TextOf(string state) => state == RegistrationRule.NotOpened ? "No registration" : state;
}

internal static class RegistrationQueries
{
    public static IQueryable<Registration> WithCourses(this IQueryable<Registration> query) => query.AsNoTracking().AsSplitQuery()
        .Include(r => r.Section).Include(r => r.Courses).ThenInclude(c => c.Offering).ThenInclude(o => o.CurriculumCourse).ThenInclude(c => c.Course);
}
