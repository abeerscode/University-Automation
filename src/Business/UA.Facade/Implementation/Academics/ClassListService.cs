using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Faculty;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>FR-FAC-07, FR-FAC-08, FR-ACA-17: who takes a course, for its teachers and for the department.</summary>
internal sealed class ClassListService(
    IRepository<Offering> offerings, IRepository<RegistrationCourse> lines, AttendanceBook book, Exporter exporter, IDocumentService documents, IAccessService access, ICurrentUser currentUser, IClock clock) : IClassListService
{
    public async Task<MyOfferingsDto> GetMineAsync(int? termId, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.OwnOfferingView, cancellationToken);
        var (choices, term) = await book.FindTermsAsync(termId, cancellationToken);
        if (term is null || await book.FindTermAsync(term.Id, cancellationToken) is not { } dates)
            return new MyOfferingsDto(choices, term, []);
        var (id, userId) = (term.Id, currentUser.UserId);
        var mine = await Whole().Where(o => o.AcademicTermId == id && o.Status == OfferingStatus.Active && o.Teachers.Any(t => t.EndedAt == null && t.Faculty.Employee.UserAccountId == userId))
            .ToListAsync(cancellationToken);
        var ids = mine.ConvertAll(o => o.Id);
        var counts = await lines.Query().Where(l => ids.Contains(l.OfferingId)).Where(book.OnClassList(dates)).GroupBy(l => l.OfferingId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        return new MyOfferingsDto(choices, term,
        [
            .. mine.OrderBy(o => o.CurriculumCourse.Course.Code, StringComparer.Ordinal).ThenBy(o => o.Section.Name, StringComparer.Ordinal).Select(o => new MyOfferingDto(
                o.Id, o.CurriculumCourse.Course.Code, o.CurriculumCourse.Title, o.CurriculumCourse.CourseType.ToString(), o.CurriculumCourse.Credits, RoutineBook.NameOf(o.Section),
                counts.GetValueOrDefault(o.Id), RoutineRule.HasClasses(o.CurriculumCourse.CourseType)))
        ]);
    }

    public async Task<ClassListDto> GetAsync(int offeringId, int pageNumber, CancellationToken cancellationToken = default)
    {
        var (offering, term, isOwn) = await LoadAsync(offeringId, cancellationToken);
        var query = OnList(offeringId, term);
        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(pageNumber, total);
        var students = await ReadAsync(query.OrderBy(l => l.Registration.StudentId).Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize), cancellationToken);
        return new ClassListDto(offeringId, term.Term.Id, term.Term.CalendarYear, term.Term.SemesterNo, offering.CurriculumCourse.Course.Code, offering.CurriculumCourse.Title, RoutineBook.NameOf(offering.Section),
            [.. offering.Teachers.Select(t => t.Faculty.Employee.NameEnglish).Order(StringComparer.Ordinal)], term.LastRegistrationDay < clock.Today,
            new PagedResult<ClassListStudentDto>(students, page, ListPaging.PageSize, total), isOwn, MayExportOwn(offering) || await access.MayAsync(Permissions.RegistrationExport, DepartmentOf(offering), cancellationToken));
    }

    public async Task<FileDownload> ExportAsync(int offeringId, ExportFormat format, CancellationToken cancellationToken = default)
    {
        var (offering, term, _) = await LoadAsync(offeringId, cancellationToken);
        var query = OnList(offeringId, term);
        var total = await query.CountAsync(cancellationToken);
        if (MayExportOwn(offering))
            exporter.CheckFile(format, total);
        else
            await exporter.CheckAsync(Permissions.RegistrationExport, DepartmentOf(offering), format, total, cancellationToken);
        var students = await ReadAsync(query.OrderBy(l => l.Registration.StudentId), cancellationToken);
        var name = string.Create(CultureInfo.InvariantCulture, $"{offering.CurriculumCourse.Course.Code} {offering.CurriculumCourse.Title}, {RoutineBook.NameOf(offering.Section)}, {term.Name}");
        return await exporter.WriteAsync(new ExportTable("Class list", "class-list",
            [name, term.LastRegistrationDay < clock.Today ? "Regular students with a confirmed registration." : "The registration is still running: the list can change.", exporter.ExportedOn()],
            [new("Student ID"), new("Name"), new("Registration")],
            [.. students.Select(s => (IReadOnlyList<object?>)[s.StudentId, s.Name, s.Registration])]),
            format, ModuleCodes.Academics, ReportCodes.ClassList, name, hasPersonalData: true, cancellationToken);
    }

    public async Task<FileDownload> OpenPhotoAsync(int offeringId, string studentId, CancellationToken cancellationToken = default)
    {
        var (_, term, _) = await LoadAsync(offeringId, cancellationToken);
        var student = await OnList(offeringId, term).Where(l => l.Registration.StudentId == studentId).Select(l => new { l.Registration.Student.NameEnglish, l.Registration.Student.PhotoDocumentId })
            .SingleOrDefaultAsync(cancellationToken);
        return await documents.OpenAsync(student?.PhotoDocumentId ?? throw new NotFoundException("This student has no photo, or is not on the class list."),
            $"Photo of {student.NameEnglish} ({studentId})", cancellationToken);
    }

    /// <summary>FR-FAC-02: a part-time or guest teacher cannot export; for the others see Q-40.</summary>
    private bool MayExportOwn(Offering offering) => offering.Teachers.Any(t => t.Faculty.Employee.UserAccountId == currentUser.UserId && !TeacherAccess.IsLimited(t.Faculty.FacultyType));

    private async Task<(Offering Offering, AttendanceTerm Term, bool IsOwn)> LoadAsync(int offeringId, CancellationToken cancellationToken)
    {
        var offering = await Whole().SingleOrDefaultAsync(o => o.Id == offeringId, cancellationToken) ?? throw NotFound();
        var isOwn = offering.Teachers.Any(t => t.Faculty.Employee.UserAccountId == currentUser.UserId);
        if (isOwn)
            await access.RequireAsync(Permissions.OwnOfferingView, cancellationToken);
        else
            await access.RequireForAsync(Permissions.RegistrationView, DepartmentOf(offering), cancellationToken);
        return (offering, await book.FindTermAsync(offering.AcademicTermId, cancellationToken) ?? throw NotFound(), isOwn);
    }

    private IQueryable<Offering> Whole() => offerings.Query().AsNoTracking().Include(o => o.CurriculumCourse).ThenInclude(c => c.Course)
        .Include(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program).Include(o => o.Teachers.Where(t => t.EndedAt == null)).ThenInclude(t => t.Faculty).ThenInclude(f => f.Employee);

    /// <summary>Only regular students have a registration, so nobody who repeats an examination is on it (FR-FAC-07).</summary>
    private IQueryable<RegistrationCourse> OnList(int offeringId, AttendanceTerm term) => lines.Query().Where(l => l.OfferingId == offeringId).Where(book.OnClassList(term));

    private static async Task<List<ClassListStudentDto>> ReadAsync(IQueryable<RegistrationCourse> query, CancellationToken cancellationToken) =>
        (await query.Select(l => new { l.Registration.StudentId, l.Registration.Student.NameEnglish, l.Registration.Status, HasPhoto = l.Registration.Student.PhotoDocumentId != null }).ToListAsync(cancellationToken))
        .ConvertAll(s => new ClassListStudentDto(s.StudentId, s.NameEnglish, s.Status.ToString(), s.HasPhoto));

    private static int DepartmentOf(Offering offering) => offering.Section.Batch.Program.DepartmentId;

    private static NotFoundException NotFound() => new("This offering does not exist, or its semester is not published. Choose one from the list.");
}
