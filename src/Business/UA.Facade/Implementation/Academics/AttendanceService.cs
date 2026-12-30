using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Faculty;
using UA.Entities.Students;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>FR-ACA-14, FR-ACA-15, FR-ACA-17: the standing to the student, the mentor and the department, during the semester and after the lock.</summary>
internal sealed class AttendanceService(
    IRepository<Registration> registrations, IRepository<Section> sections, IRepository<Offering> offerings, IRepository<ClassSession> classes, IRepository<MentorAssignment> mentors,
    IRepository<Student> students, IRepository<ExcusedAbsence> excuses, AttendanceBook book, Exporter exporter, IAccessService access, ICurrentUser currentUser, IClock clock) : IAttendanceService
{
    public async Task<AttendancePageDto> SearchAsync(AttendanceRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.AttendanceView, cancellationToken);
        var own = scope.DepartmentIds.ToList();
        var export = await access.FindScopeAsync(Permissions.AttendanceExport, cancellationToken);
        return await LoadAsync(request, sections.Query().Where(s => scope.IsUniversityWide || own.Contains(s.Batch.Program.DepartmentId)), export.IsUniversityWide || export.DepartmentIds.Count > 0,
            isWhole: false, cancellationToken);
    }

    public async Task<FileDownload> ExportAsync(AttendanceRequest request, ExportFormat format, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.AttendanceExport, cancellationToken);
        var own = scope.DepartmentIds.ToList();
        var found = await LoadAsync(request, sections.Query().Where(s => scope.IsUniversityWide || own.Contains(s.Batch.Program.DepartmentId)), true, isWhole: true, cancellationToken);
        if (found.Term is not { } term)
            throw new NotFoundException("No semester is published, so there is no attendance to export.");
        await exporter.CheckAsync(Permissions.AttendanceExport, scope.IsUniversityWide ? null : own.Cast<int?>().FirstOrDefault(), format, found.Students.Items.Count, cancellationToken);
        // Only the students of one section have the same courses.
        List<string> codes = found.Section is null ? [] : [.. found.Students.Items.SelectMany(s => s.Courses).Select(c => c.Code).Distinct().Order(StringComparer.Ordinal)];
        var filters = string.Create(CultureInfo.InvariantCulture, $"Semester: {term.CalendarYear}, Semester {term.SemesterNo}. Section: {found.Section?.Name ?? "All"}. Standing: {request.Standing ?? "All"}");
        return await exporter.WriteAsync(new ExportTable("Attendance and standing", "attendance",
            [filters, found.IsLocked ? "The standing is final." : "The semester is not over: the standing can still change.", exporter.ExportedOn()],
            [
                new("Student ID"), new("Name"), new("Section"), .. codes.Select(c => new ExportColumn($"{c} %", ExportColumnKind.Number)), new("Average %", ExportColumnKind.Number), new("Standing")
            ],
            [
                .. found.Students.Items.Select(s => (IReadOnlyList<object?>)
                    [s.StudentId, s.Name, s.Section, .. codes.Select(c => (object?)s.Courses.FirstOrDefault(x => x.Code == c)?.Percent), s.Average, s.Standing])
            ]), format, ModuleCodes.Academics, ReportCodes.Attendance, filters, hasPersonalData: true, cancellationToken);
    }

    public async Task<MyMentoredAttendanceDto> GetMentoredAsync(int? sectionId, int? termId, int pageNumber, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.OwnSectionView, cancellationToken);
        var mine = await MentoredSections().Include(s => s.Batch).ThenInclude(b => b.Program).AsNoTracking().OrderBy(s => s.Batch.AdmissionYear).ThenBy(s => s.Name).ToListAsync(cancellationToken);
        List<MentoredSectionDto> choices = [.. mine.Select(s => new MentoredSectionDto(s.Id, RoutineBook.NameOf(s)))];
        if (choices.Count == 0)
            return new MyMentoredAttendanceDto([], null);
        // A section that somebody else mentors is as if it did not exist (SR-04).
        var chosen = choices.Find(s => s.SectionId == sectionId) ?? (sectionId is null ? choices[0] : throw new NotFoundException("You do not mentor this section. Choose one from the list."));
        return new MyMentoredAttendanceDto(choices, await LoadAsync(new AttendanceRequest(termId, chosen.SectionId, null, pageNumber), MentoredSections(), false, isWhole: false, cancellationToken));
    }

    public async Task<int?> CountLowAsync(CancellationToken cancellationToken = default)
    {
        if ((await access.FindScopeAsync(Permissions.OwnSectionView, cancellationToken)).Roles.Count == 0)
            return null;
        var ids = await MentoredSections().Select(s => s.Id).ToListAsync(cancellationToken);
        var (_, present) = await book.FindTermsAsync(null, cancellationToken);
        if (ids.Count == 0 || present is not { IsPresent: true } || await book.FindTermAsync(present.Id, cancellationToken) is not { } term)
            return null;
        return (await book.ComputeAsync(term, registrations.Query().Where(book.Counts(term)).Where(r => ids.Contains(r.SectionId)), cancellationToken))
            .Count(s => s.Standing is AttendanceStandingType.NonCollegiate or AttendanceStandingType.DisCollegiate);
    }

    public async Task<StandingCountsDto?> CountInDepartmentAsync(CancellationToken cancellationToken = default)
    {
        var own = new HashSet<int>();
        foreach (var role in new[] { Roles.DepartmentChairman, Roles.DepartmentCoordinator }.Where(currentUser.IsInRole))
            own.UnionWith((await access.FindScopeAsync(Permissions.AttendanceView, role, cancellationToken)).DepartmentIds);
        var (_, present) = await book.FindTermsAsync(null, cancellationToken);
        if (own.Count == 0 || present is not { IsPresent: true } || await book.FindTermAsync(present.Id, cancellationToken) is not { } term)
            return null;
        var ids = own.ToList();
        var found = await book.ComputeAsync(term, registrations.Query().Where(book.Counts(term)).Where(r => ids.Contains(r.Section.Batch.Program.DepartmentId)), cancellationToken);
        return new StandingCountsDto(present.Id, found.Count(s => s.Standing == AttendanceStandingType.NonCollegiate), found.Count(s => s.Standing == AttendanceStandingType.DisCollegiate));
    }

    public async Task<MyAttendanceDto?> GetMineAsync(int? termId, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId;
        if (userId is null || await students.Query().Where(s => s.UserAccountId == userId).Select(s => s.StudentId).SingleOrDefaultAsync(cancellationToken) is not { } studentId)
            return null;
        var inTerms = await registrations.Query().Where(r => r.StudentId == studentId && r.Status != RegistrationStatus.Cancelled).Select(r => r.AcademicTermId).ToListAsync(cancellationToken);
        var (all, _) = await book.FindTermsAsync(null, cancellationToken);
        List<OfferingTermDto> choices = [.. all.Where(t => inTerms.Contains(t.Id))];
        var chosen = choices.Find(t => t.Id == termId) ?? choices.Find(t => t.IsPresent) ?? choices.FirstOrDefault();
        if (chosen is null || await book.FindTermAsync(chosen.Id, cancellationToken) is not { } term)
            return new MyAttendanceDto(choices, null, null, 0, 0, false, null, []);
        var mine = (await book.ComputeAsync(term, registrations.Query().Where(book.Counts(term)).Where(r => r.StudentId == studentId), cancellationToken)).SingleOrDefault();
        var id = chosen.Id;
        var excused = await excuses.Query().Where(e => e.Registration.StudentId == studentId && e.Registration.AcademicTermId == id
                && (e.Status == ExcusedAbsenceStatus.Approved || e.Status == ExcusedAbsenceStatus.Requested || e.Status == ExcusedAbsenceStatus.Refused))
            .OrderBy(e => e.FromDate).Select(e => new { e.FromDate, e.ToDate, e.Status }).ToListAsync(cancellationToken);
        return new MyAttendanceDto(choices, chosen, mine is null ? null : AttendanceBook.ToDto(mine, ""), mine?.Collegiate ?? 0, mine?.DisCollegiate ?? 0, mine?.IsFixed ?? false, term.LockOn,
            [.. excused.Select(e => new ExcusedDaysDto(e.FromDate, e.ToDate, e.Status.ToString()))]);
    }

    private IQueryable<Section> MentoredSections()
    {
        var userId = currentUser.UserId;
        return sections.Query().Where(s => mentors.Query().Any(m => m.SectionId == s.Id && m.EndedAt == null && m.Faculty.Employee.UserAccountId == userId));
    }

    /// <param name="reachable">The sections that the user may see.</param>
    /// <param name="isWhole">All students, for an export.</param>
    private async Task<AttendancePageDto> LoadAsync(AttendanceRequest request, IQueryable<Section> reachable, bool canExport, bool isWhole, CancellationToken cancellationToken)
    {
        var (choices, chosen) = await book.FindTermsAsync(request.TermId, cancellationToken);
        if (chosen is null || await book.FindTermAsync(chosen.Id, cancellationToken) is not { } term)
            return new AttendancePageDto(choices, null, [], null, new PagedResult<StudentAttendanceDto>([], 1, ListPaging.PageSize, 0), null, false, [], false);
        var termId = chosen.Id;
        var known = await reachable.AsNoTracking().Include(s => s.Batch).ThenInclude(b => b.Program).Where(s => registrations.Query().Any(r => r.AcademicTermId == termId && r.SectionId == s.Id
            && r.Status != RegistrationStatus.Cancelled)).OrderBy(s => s.Batch.Program.Code).ThenByDescending(s => s.Batch.AdmissionYear).ThenBy(s => s.Name).ToListAsync(cancellationToken);
        var names = known.ToDictionary(s => s.Id, RoutineBook.NameOf);
        if (request.SectionId is { } wanted && !names.ContainsKey(wanted) && !await reachable.AnyAsync(s => s.Id == wanted, cancellationToken))
            throw new NotFoundException("This section does not exist, or it is not in your care. Choose one from the list.");

        List<int> ids = request.SectionId is { } only ? [only] : [.. names.Keys];
        var query = registrations.Query().Where(r => r.AcademicTermId == termId && ids.Contains(r.SectionId)).Where(book.Counts(term));
        PagedResult<StudentAttendanceDto> page;
        StudentAttendanceDto ToDto(StudentStanding s) => AttendanceBook.ToDto(s, names.GetValueOrDefault(s.SectionId, ""));
        if (request.Standing is null && !isWhole)
        {
            var total = await query.CountAsync(cancellationToken);
            var number = ListPaging.PageFor(request.PageNumber, total);
            var some = await query.OrderBy(r => r.StudentId).Skip((number - 1) * ListPaging.PageSize).Take(ListPaging.PageSize).Select(r => r.Id).ToListAsync(cancellationToken);
            page = new([.. (await book.ComputeAsync(term, registrations.Query().Where(r => some.Contains(r.Id)), cancellationToken)).Select(ToDto)], number, ListPaging.PageSize, total);
        }
        else
        {
            List<StudentAttendanceDto> all = [.. (await book.ComputeAsync(term, query, cancellationToken)).Where(s => request.Standing is null || s.Standing.ToString() == request.Standing).Select(ToDto)];
            var number = isWhole ? 1 : ListPaging.PageFor(request.PageNumber, all.Count);
            page = isWhole ? new(all, 1, Math.Max(all.Count, 1), all.Count) : new([.. all.Skip((number - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)], number, ListPaging.PageSize, all.Count);
        }

        var empty = await offerings.Query().Where(o => o.AcademicTermId == termId && ids.Contains(o.SectionId) && o.Status == OfferingStatus.Active
                && (o.CurriculumCourse.CourseType == CourseType.Theory || o.CurriculumCourse.CourseType == CourseType.Sessional)
                && !classes.Query().Any(c => c.OfferingId == o.Id && c.Status == ClassStatus.Held))
            .OrderBy(o => o.SectionId).ThenBy(o => o.CurriculumCourse.Course.Code).Select(o => new { o.CurriculumCourse.Course.Code, o.SectionId }).ToListAsync(cancellationToken);
        return new AttendancePageDto(choices, chosen, [.. known.Select(s => new OptionDto(s.Id, names[s.Id]))],
            request.SectionId is { } id && names.TryGetValue(id, out var name) ? new OptionDto(id, name) : null, page, term.LockOn, term.IsLockedOn(clock.Today),
            [.. empty.Select(o => $"{o.Code}, {names.GetValueOrDefault(o.SectionId, "")}")], canExport && page.TotalCount > 0);
    }
}
