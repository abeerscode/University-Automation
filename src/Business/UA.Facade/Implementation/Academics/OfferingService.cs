using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// FR-ACA-07. The unique index on semester, section and course makes the generation repeatable: of two runs at the same
/// moment the second one conflicts and adds nothing (SR-12).
/// </summary>
internal sealed class OfferingService(
    IRepository<Offering> offerings, IRepository<AcademicTerm> terms, IRepository<Batch> batches, IRepository<CurriculumCourse> courses,
    RegistrationBook registrations, RoutineBook routine, IAccessService access, AuditContext auditContext, IClock clock, IUnitOfWork unitOfWork) : IOfferingService
{
    public async Task<IReadOnlyList<OfferingTermDto>> GetTermsAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.OfferingView, cancellationToken);
        var rows = await terms.Query().AsNoTracking().Where(t => t.PublishedAt != null).OrderByDescending(t => t.CalendarYear).ThenByDescending(t => t.SemesterNo)
            .ToListAsync(cancellationToken);
        return [.. rows.Select(t =>
        {
            var semester = SemesterOf(t);
            return new OfferingTermDto(t.Id, t.CalendarYear, t.SemesterNo, semester.Contains(clock.Today), FindEndedProblem(t) is null);
        })];
    }

    public async Task<PagedResult<OfferingListItemDto>> SearchAsync(OfferingSearchRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.OfferingView, cancellationToken);
        var query = offerings.Query().AsNoTracking().Where(o => o.AcademicTermId == request.TermId
            && (scope.IsUniversityWide || scope.DepartmentIds.Contains(o.Section.Batch.Program.DepartmentId)));
        if (request.DepartmentId is { } departmentId)
            query = query.Where(o => o.Section.Batch.Program.DepartmentId == departmentId);
        if (request.AdmissionYear is { } year)
            query = query.Where(o => o.Section.Batch.AdmissionYear == year);
        if (!string.IsNullOrWhiteSpace(request.Text))
        {
            var text = request.Text.Trim();
            query = query.Where(o => o.CurriculumCourse.Course.Code.Contains(text) || o.CurriculumCourse.Title.Contains(text));
        }

        if (Enum.TryParse<OfferingStatus>(request.Status, out var status))
            query = query.Where(o => o.Status == status);

        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var rows = await query.OrderBy(o => o.Section.Batch.Program.Code).ThenByDescending(o => o.Section.Batch.AdmissionYear)
            .ThenBy(o => o.CurriculumCourse.Course.Code).ThenBy(o => o.Section.RollFrom).ThenBy(o => o.Id)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .Select(o => new
            {
                o.Id, o.CurriculumCourse.Course.Code, o.CurriculumCourse.Title, o.CurriculumCourse.Credits, o.CurriculumCourse.CourseType,
                ProgramCode = o.Section.Batch.Program.Code, o.Section.Batch.AdmissionYear, SectionName = o.Section.Name, o.Status,
                o.Section.Batch.Program.DepartmentId, o.RowVersion
            })
            .ToListAsync(cancellationToken);
        var term = await terms.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == request.TermId, cancellationToken);
        var isOpen = term is not null && FindEndedProblem(term) is null;
        var manage = await access.FindScopeAsync(Permissions.OfferingManage, cancellationToken);
        return new PagedResult<OfferingListItemDto>(
            [.. rows.Select(o => new OfferingListItemDto(
                o.Id, o.Code, o.Title, o.Credits, o.CourseType.ToString(), o.ProgramCode, o.AdmissionYear, o.SectionName, o.Status.ToString(),
                isOpen && manage.Covers(o.DepartmentId), Convert.ToBase64String(o.RowVersion)))],
            page, ListPaging.PageSize, total);
    }

    public async Task<OfferingDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.OfferingView, cancellationToken);
        var offering = await offerings.Query().AsNoTracking().AsSplitQuery()
            .Include(o => o.AcademicTerm).Include(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .Include(o => o.CurriculumCourse).ThenInclude(c => c.Course)
            .Include(o => o.MarkSchemeVersion).ThenInclude(v => v.MarkScheme).Include(o => o.MarkSchemeVersion).ThenInclude(v => v.Components)
            .SingleOrDefaultAsync(o => o.Id == id, cancellationToken) ?? throw NotFound();
        var (batch, course, scheme) = (offering.Section.Batch, offering.CurriculumCourse, offering.MarkSchemeVersion);
        if (!Covers(scope, batch.Program.DepartmentId))
            throw new AccessDeniedException("This offering belongs to a department outside your roles.");

        return new OfferingDto(
            offering.Id, offering.AcademicTermId, offering.AcademicTerm.CalendarYear, offering.AcademicTerm.SemesterNo, course.Course.Code,
            course.Title, course.Credits, course.CourseType.ToString(), course.YearNo, course.SemesterNo, batch.Program.Code, batch.AdmissionYear,
            offering.Section.Name, scheme.MarkScheme.Name, scheme.VersionNo,
            [.. scheme.Components.OrderBy(c => c.SortOrder).Select(c => new OfferingComponentDto(c.ComponentType.ToString(), c.MaxMarks))],
            offering.Status.ToString(), offering.CancellationReason,
            FindEndedProblem(offering.AcademicTerm) is null
                && await access.MayAsync(Permissions.OfferingManage, batch.Program.DepartmentId, cancellationToken),
            Convert.ToBase64String(offering.RowVersion));
    }

    public async Task<IReadOnlyList<OfferingPlanDto>> GetPlanAsync(int termId, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.OfferingManage, cancellationToken);
        var term = await FindOpenTermAsync(termId, cancellationToken);
        return [.. (await PlanAsync(term, scope, cancellationToken)).Select(p => new OfferingPlanDto(
            p.Batch.Program.Department.Code, p.Batch.Program.Code, p.Batch.AdmissionYear, p.At.YearNo, p.At.SemesterNo, p.Batch.Sections.Count,
            p.CourseCount, p.Existing, p.Missing.Count, p.Problem))];
    }

    public async Task<int> GenerateAsync(int termId, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.OfferingManage, cancellationToken);
        var term = await FindOpenTermAsync(termId, cancellationToken);
        var plans = await PlanAsync(term, scope, cancellationToken);
        var missing = plans.SelectMany(p => p.Missing).ToList();
        if (missing.Count == 0)
        {
            var problems = plans.Where(p => p.Problem is not null).Select(p => $"{Name(p.Batch)}: {p.Problem}").ToList();
            throw Refuse(problems.Count > 0 ? string.Join(" ", problems)
                : plans.Count == 0 ? "No batch of your department studies in this semester. The Registrar makes the batches."
                : "Every section has its offerings of this semester already. Nothing needs to be done.");
        }

        List<Offering> added = [.. missing.Select(m => NewOffering(termId, m.SectionId, m.CurriculumCourseId, m.MarkSchemeVersionId))];
        foreach (var offering in added)
            await offerings.AddAsync(offering, cancellationToken);
        await registrations.AddOfferingsAsync(termId, added, cancellationToken);
        auditContext.Summary = "Generated from the curriculum of the batch";
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return missing.Count;
    }

    public async Task<OfferingOptionsDto> GetOptionsAsync(int termId, int? sectionId, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.OfferingManage, cancellationToken);
        var term = await FindOpenTermAsync(termId, cancellationToken);
        var studying = await FindBatchesAsync(term, scope, cancellationToken);
        List<OptionDto> sections = [.. studying.SelectMany(b => b.Sections.OrderBy(s => s.RollFrom).Select(s => new OptionDto(s.Id, $"{Name(b)}, section {s.Name}")))];
        if (sectionId is null || studying.SingleOrDefault(b => b.Sections.Any(s => s.Id == sectionId)) is not { } batch)
            return new OfferingOptionsDto(sections, []);

        var offered = await offerings.Query().Where(o => o.AcademicTermId == termId && o.SectionId == sectionId)
            .Select(o => o.CurriculumCourseId).ToListAsync(cancellationToken);
        var free = await courses.Query().AsNoTracking().Include(c => c.Course)
            .Where(c => c.CurriculumVersionId == batch.CurriculumVersionId && !offered.Contains(c.Id))
            .OrderBy(c => c.YearNo).ThenBy(c => c.SemesterNo).ThenBy(c => c.Course.Code).ToListAsync(cancellationToken);
        return new OfferingOptionsDto(sections, [.. free.Select(c => new OptionDto(c.Id, $"{c.Course.Code} {c.Title} (Year {c.YearNo}, Semester {c.SemesterNo})"))]);
    }

    public async Task<int> AddAsync(int termId, int sectionId, int curriculumCourseId, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.OfferingManage, cancellationToken);
        var term = await FindOpenTermAsync(termId, cancellationToken);
        var batch = (await FindBatchesAsync(term, scope, cancellationToken)).SingleOrDefault(b => b.Sections.Any(s => s.Id == sectionId))
            ?? throw Refuse("This section does not study in this semester, or it is not of your department. Choose one from the list.");
        var course = await courses.Query().AsNoTracking().AsSplitQuery().Include(c => c.Course).Include(c => c.MarkScheme).ThenInclude(s => s.Versions)
            .SingleOrDefaultAsync(c => c.Id == curriculumCourseId && c.CurriculumVersionId == batch.CurriculumVersionId, cancellationToken)
            ?? throw new BusinessRuleException("BR-05", "This course is not in the curriculum that the batch follows. Choose one from the list.");
        if (await offerings.Query().AnyAsync(o => o.AcademicTermId == termId && o.SectionId == sectionId && o.CurriculumCourseId == course.Id, cancellationToken))
            throw Refuse($"{course.Course.Code} has an offering for this section already. Open it from the list; a cancelled one can be set active again.");
        var version = FindSchemeVersion(course, term) ?? throw Refuse(SchemeProblem(course));

        var offering = NewOffering(termId, sectionId, course.Id, version);
        await offerings.AddAsync(offering, cancellationToken);
        await registrations.AddOfferingsAsync(termId, [offering], cancellationToken);
        auditContext.Summary = "Added by hand";
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return offering.Id;
    }

    public async Task CancelAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default)
    {
        var offering = await LoadForChangeAsync(id, rowVersion, cancellationToken);
        if (offering.Status == OfferingStatus.Cancelled)
            throw Refuse("This offering is cancelled already. Nothing needs to be done.");
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason is missing. Say why the section does not take this course in this semester.");

        offering.Status = OfferingStatus.Cancelled;
        offering.CancellationReason = reason.Trim();
        await registrations.EndOfferingAsync(offering, $"The course is cancelled for this section. {offering.CancellationReason}", cancellationToken);
        await routine.EndOfferingAsync(id, $"The course is cancelled for this section. {offering.CancellationReason}", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RestoreAsync(int id, string rowVersion, CancellationToken cancellationToken = default)
    {
        var offering = await LoadForChangeAsync(id, rowVersion, cancellationToken);
        if (offering.Status == OfferingStatus.Active)
            throw Refuse("This offering is active already. Nothing needs to be done.");

        offering.Status = OfferingStatus.Active;
        offering.CancellationReason = null; // the audit log keeps it
        await registrations.AddOfferingsAsync(offering.AcademicTermId, [offering], cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Offering> LoadForChangeAsync(int id, string rowVersion, CancellationToken cancellationToken)
    {
        var offering = await offerings.Query().Include(o => o.AcademicTerm).Include(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .SingleOrDefaultAsync(o => o.Id == id, cancellationToken) ?? throw NotFound();
        await access.RequireForAsync(Permissions.OfferingManage, offering.Section.Batch.Program.DepartmentId, cancellationToken);
        if (Convert.ToBase64String(offering.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        RequireOpen(offering.AcademicTerm);
        return offering;
    }

    private async Task<AcademicTerm> FindOpenTermAsync(int termId, CancellationToken cancellationToken)
    {
        var term = await terms.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == termId, cancellationToken)
            ?? throw new NotFoundException("This semester is not in the academic calendar. Choose one from the list.");
        if (term.PublishedAt is null)
            throw Refuse("The calendar of this semester is not published yet. The Registrar publishes it under Academic calendar; the offerings follow then.");
        RequireOpen(term);
        return term;
    }

    /// <summary>The batches of the user's departments that study in the semester.</summary>
    private async Task<List<Batch>> FindBatchesAsync(AcademicTerm term, AccessScopeDto scope, CancellationToken cancellationToken)
    {
        var rows = await batches.Query().AsNoTracking().Include(b => b.Program).ThenInclude(p => p.Department).Include(b => b.Sections)
            .Where(b => b.ArchivedAt == null && b.AdmissionYear <= term.CalendarYear
                && (scope.IsUniversityWide || scope.DepartmentIds.Contains(b.Program.DepartmentId)))
            .OrderBy(b => b.Program.Code).ThenByDescending(b => b.AdmissionYear).ToListAsync(cancellationToken);
        return [.. rows.Where(b => BatchRule.SemesterOf(b.AdmissionYear, SemesterOf(term).Start) is not null)];
    }

    private async Task<List<Plan>> PlanAsync(AcademicTerm term, AccessScopeDto scope, CancellationToken cancellationToken)
    {
        var studying = await FindBatchesAsync(term, scope, cancellationToken);
        var versionIds = studying.Select(b => b.CurriculumVersionId).Distinct().ToList();
        var lines = await courses.Query().AsNoTracking().AsSplitQuery().Include(c => c.Course).Include(c => c.MarkScheme).ThenInclude(s => s.Versions)
            .Where(c => versionIds.Contains(c.CurriculumVersionId)).OrderBy(c => c.Course.Code).ToListAsync(cancellationToken);
        var existing = (await offerings.Query().Where(o => o.AcademicTermId == term.Id)
            .Select(o => new { o.SectionId, o.CurriculumCourseId }).ToListAsync(cancellationToken))
            .Select(o => (o.SectionId, o.CurriculumCourseId)).ToHashSet();

        var plans = new List<Plan>(studying.Count);
        foreach (var batch in studying)
        {
            var at = BatchRule.SemesterOf(batch.AdmissionYear, SemesterOf(term).Start)!;
            var taught = lines.Where(c => c.CurriculumVersionId == batch.CurriculumVersionId
                && OfferingRule.IsTaught(c.YearNo, c.SemesterNo, c.DurationSemesters, at)).ToList();
            var problem = taught.Count == 0
                ? "The curriculum has no course in this semester."
                : taught.Where(c => FindSchemeVersion(c, term) is null).Select(SchemeProblem).FirstOrDefault();
            var wanted = (from section in batch.Sections from course in taught select (Section: section, Course: course)).ToList();
            var missing = wanted.Where(w => !existing.Contains((w.Section.Id, w.Course.Id))).ToList();
            plans.Add(new Plan(batch, at, taught.Count, wanted.Count - missing.Count,
                problem is null ? [.. missing.Select(m => new NewLine(m.Section.Id, m.Course.Id, FindSchemeVersion(m.Course, term)!.Value))] : [], problem));
        }

        return plans;
    }

    private void RequireOpen(AcademicTerm term)
    {
        if (FindEndedProblem(term) is { } problem)
            throw Refuse(problem);
    }

    private string? FindEndedProblem(AcademicTerm term) => OfferingRule.FindEndedProblem(SemesterOf(term).End, clock.Today);

    private static int? FindSchemeVersion(CurriculumCourse course, AcademicTerm term) =>
        MarkSchemeVersioning.InForce(course.MarkScheme.Versions.Select(v => new SchemeVersion(v.Id, v.EffectiveFrom, v.IsCurrent)), SemesterOf(term).Start)?.Id;

    private static string SchemeProblem(CurriculumCourse course) =>
        $"The mark scheme \"{course.MarkScheme.Name}\" of {course.Course.Code} has no version in force on the first day of the semester. The Chairman must add one first.";

    private static Offering NewOffering(int termId, int sectionId, int courseId, int schemeVersionId) => new()
    {
        AcademicTermId = termId, SectionId = sectionId, CurriculumCourseId = courseId, MarkSchemeVersionId = schemeVersionId
    };

    private static DayRange SemesterOf(AcademicTerm term) => AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo);

    private static bool Covers(AccessScopeDto scope, int departmentId) => scope.IsUniversityWide || scope.DepartmentIds.Contains(departmentId);

    private static string Name(Batch batch) => string.Create(CultureInfo.InvariantCulture, $"{batch.Program.Code}, batch of {batch.AdmissionYear}");

    private static BusinessRuleException Refuse(string message) => new(OfferingRule.RuleId, message);

    private static NotFoundException NotFound() => new("This offering does not exist. Choose one from the list.");

    private sealed record NewLine(int SectionId, int CurriculumCourseId, int MarkSchemeVersionId);

    /// <param name="Existing">Of the courses that the curriculum gives.</param>
    private sealed record Plan(Batch Batch, YearSemester At, int CourseCount, int Existing, IReadOnlyList<NewLine> Missing, string? Problem);
}
