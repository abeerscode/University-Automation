using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Faculty;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Faculty;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Faculty;

/// <summary>
/// FR-FAC-05, FR-FAC-09 (FAC2). Every change also writes the row of the offering, so its RowVersion finds a second person who
/// assigns, divides or cancels at the same moment (SR-12).
/// </summary>
internal sealed class OfferingTeacherService(
    IRepository<Offering> offerings, IRepository<OfferingTeacher> assignments, IRepository<FacultyMember> teachers, IRepository<UserRole> userRoles,
    IRepository<CourseResult> results, RoutineHandover handover, IApprovalReferenceService approvals, IAccessService access,
    IClock clock, IUnitOfWork unitOfWork) : IOfferingTeacherService
{
    /// <summary>FAC2, point 4: nobody teaches the offering, or one of its teachers is on leave or gone and has to be replaced.</summary>
    private static readonly Expression<Func<Offering, bool>> NeedsTeacher = o => !o.Teachers.Any(t => t.EndedAt == null)
        || o.Teachers.Any(t => t.EndedAt == null && (!t.Faculty.IsActive || t.Faculty.Employee.Status != EmployeeStatus.Active));

    public async Task<OfferingTeacherListDto> SearchAsync(OfferingTeacherSearchRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.OfferingTeacherManage, cancellationToken);
        var own = scope.DepartmentIds.ToList();
        var query = offerings.Query().AsNoTracking().Where(o => o.AcademicTermId == request.TermId && o.Status == OfferingStatus.Active
            && (scope.IsUniversityWide || own.Contains(o.Section.Batch.Program.DepartmentId)));
        if (request.DepartmentId is { } departmentId)
            query = query.Where(o => o.Section.Batch.Program.DepartmentId == departmentId);
        if (request.AdmissionYear is { } year)
            query = query.Where(o => o.Section.Batch.AdmissionYear == year);
        if (!string.IsNullOrWhiteSpace(request.Text))
        {
            var text = request.Text.Trim();
            query = query.Where(o => o.CurriculumCourse.Course.Code.Contains(text) || o.CurriculumCourse.Title.Contains(text)
                || o.Teachers.Any(t => t.EndedAt == null && t.Faculty.Employee.NameEnglish.Contains(text)));
        }

        // Once the marks of an ended semester are published, its teachers are history and nobody has to be found any more.
        var open = query.Where(NeedsTeacher).Where(o => !results.Query().Any(r => r.ExamEntryCourse!.OfferingId == o.Id));
        var needing = await open.Select(o => o.Id).ToListAsync(cancellationToken);
        var without = needing.Count;
        if (request.OnlyWithoutTeacher)
            query = open;

        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var rows = await query.OrderBy(o => o.Section.Batch.Program.Code).ThenByDescending(o => o.Section.Batch.AdmissionYear)
            .ThenBy(o => o.CurriculumCourse.Course.Code).ThenBy(o => o.Section.RollFrom).ThenBy(o => o.Id)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .Select(o => new
            {
                o.Id, o.CurriculumCourse.Course.Code, o.CurriculumCourse.Title, Program = o.Section.Batch.Program.Code, o.Section.Batch.AdmissionYear, Section = o.Section.Name,
                Teachers = o.Teachers.Where(t => t.EndedAt == null).OrderBy(t => t.AssignedAt)
                    .Select(t => new { t.Faculty.Employee.NameEnglish, t.Faculty.Employee.Status, t.Faculty.IsActive }).ToList()
            }).ToListAsync(cancellationToken);
        return new OfferingTeacherListDto(new PagedResult<OfferingTeacherListItemDto>(
            [.. rows.Select(o => new OfferingTeacherListItemDto(o.Id, o.Code, o.Title, o.Program, o.AdmissionYear, o.Section,
                [.. o.Teachers.Select(t => t.NameEnglish + StatusNote(t.Status, t.IsActive))],
                needing.Contains(o.Id)))],
            page, ListPaging.PageSize, total), without);
    }

    public async Task<IReadOnlyList<OpenOfferingsDto>?> FindWithoutTeacherAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.FindScopeAsync(Permissions.OfferingTeacherManage, cancellationToken);
        if (!scope.IsUniversityWide && scope.DepartmentIds.Count == 0)
            return null;
        var own = scope.DepartmentIds.ToList();
        var (year, semesterNo) = (clock.Today.Year, clock.Today.Month <= 6 ? 1 : 2);
        return await offerings.Query().Where(o => o.Status == OfferingStatus.Active && (scope.IsUniversityWide || own.Contains(o.Section.Batch.Program.DepartmentId))
                && (o.AcademicTerm.CalendarYear > year || (o.AcademicTerm.CalendarYear == year && o.AcademicTerm.SemesterNo >= semesterNo)))
            .Where(NeedsTeacher).GroupBy(o => new { o.AcademicTermId, o.AcademicTerm.CalendarYear, o.AcademicTerm.SemesterNo })
            .OrderBy(g => g.Key.CalendarYear).ThenBy(g => g.Key.SemesterNo)
            .Select(g => new OpenOfferingsDto(g.Key.AcademicTermId, g.Key.CalendarYear, g.Key.SemesterNo, g.Count())).ToListAsync(cancellationToken);
    }

    public async Task<OfferingTeachersDto> GetAsync(int offeringId, CancellationToken cancellationToken = default)
    {
        var offering = await LoadAsync(offeringId, forChange: false, cancellationToken);
        await RequireVisibleAsync(offering, cancellationToken);
        var current = Current(offering);
        var parts = Parts(offering);
        var holders = current.SelectMany(t => t.Duties.Where(d => d.EndedAt is null).Select(d => (Duty: new TeachingDuty(d.ComponentType, d.PaperPart), t.FacultyId)))
            .ToDictionary(d => d.Duty, d => d.FacultyId);
        var closed = await FindPeriodProblemAsync(offering, fillsGap: true, cancellationToken) ?? CancelledProblem(offering);
        var today = clock.Today;
        var accounts = current.Select(t => t.Faculty.Employee.UserAccountId).ToList();
        var withRole = await userRoles.Query().AsNoTracking().Where(r => accounts.Contains(r.UserAccountId) && r.Role.Code == Roles.Teacher)
            .Where(RoleInForce.On(today)).Select(r => r.UserAccountId).ToListAsync(cancellationToken);
        var successors = offering.Teachers.Where(t => t.ReplacesId is not null).ToDictionary(t => t.ReplacesId!.Value, t => t.Faculty.Employee.NameEnglish);
        var (batch, course) = (offering.Section.Batch, offering.CurriculumCourse);
        return new OfferingTeachersDto(
            offering.Id, offering.AcademicTermId, offering.AcademicTerm.CalendarYear, offering.AcademicTerm.SemesterNo, course.Course.Code, course.Title,
            batch.Program.Code, batch.AdmissionYear, offering.Section.Name,
            [.. current.Select(t => new CurrentTeacherDto(
                t.Id, t.FacultyId, t.Faculty.Employee.NameEnglish, t.Faculty.Designation.ToString(), t.Faculty.Department.Code,
                (t.Faculty.IsActive ? t.Faculty.Employee.Status : EmployeeStatus.Left).ToString(), t.AssignedAt, t.ApprovalRecord?.ReferenceNo,
                [.. parts.Where(p => holders.GetValueOrDefault(p) == t.FacultyId).Select(PartName)], !withRole.Contains(t.Faculty.Employee.UserAccountId)))],
            [.. offering.Teachers.Where(t => t.EndedAt is not null).OrderByDescending(t => t.EndedAt)
                .Select(t => new PastTeacherDto(t.Faculty.Employee.NameEnglish, t.AssignedAt, t.EndedAt!.Value, t.EndReason!, successors.GetValueOrDefault(t.Id)))],
            [.. parts.Select(p => new TeachingPartDto(PartKey(p), PartName(p), holders.TryGetValue(p, out var id) ? id : null))],
            current.Count > 1 && parts.Any(p => !holders.ContainsKey(p)),
            closed is null && await access.MayAsync(Permissions.OfferingTeacherManage, batch.Program.DepartmentId, cancellationToken), closed,
            Convert.ToBase64String(offering.RowVersion));
    }

    public async Task<IReadOnlyList<TeacherChoiceDto>> GetChoicesAsync(int offeringId, CancellationToken cancellationToken = default)
    {
        var offering = await LoadAsync(offeringId, forChange: false, cancellationToken);
        await access.RequireForAsync(Permissions.OfferingTeacherManage, offering.Section.Batch.Program.DepartmentId, cancellationToken);
        var taken = Current(offering).Select(t => t.FacultyId).ToList();
        var own = offering.Section.Batch.Program.DepartmentId;
        var rows = await teachers.Query().AsNoTracking().Include(t => t.Employee).ThenInclude(e => e.UserAccount).Include(t => t.Department)
            .Where(t => t.IsActive && t.Employee.Status == EmployeeStatus.Active && !taken.Contains(t.Id))
            .OrderBy(t => t.DepartmentId == own ? 0 : 1).ThenBy(t => t.Department.Code).ThenBy(t => t.Employee.NameEnglish).ToListAsync(cancellationToken);
        return [.. rows.Where(t => OfferingTeacherRule.FindTeacherProblem(t, SemesterEnd(offering), clock.Today) is null)
            .Select(t => new TeacherChoiceDto(t.Id, t.Employee.NameEnglish, t.Designation.ToString(), t.Department.Code))];
    }

    public Task AssignAsync(AssignTeacherRequest request, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var offering = await LoadForChangeAsync(request.OfferingId, request.RowVersion, cancellationToken);
        var current = Current(offering);
        var fillsGap = current.Count == 0;
        await RequirePeriodAsync(offering, fillsGap, cancellationToken);
        if (current.Exists(t => t.FacultyId == request.FacultyId))
            throw Refuse("This person teaches the offering already. Choose another teacher.");
        var assignment = await AddAsync(offering, request.FacultyId, request.ApprovalReference, null, cancellationToken);
        Divide(offering, [.. current, assignment], request.Division);
        if (fillsGap)
            await handover.MoveAsync(offering.Id, [request.FacultyId], request.FacultyId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }, cancellationToken);

    public Task DivideAsync(int offeringId, string rowVersion, IReadOnlyDictionary<string, int> division, CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var offering = await LoadForChangeAsync(offeringId, rowVersion, cancellationToken);
            await RequirePeriodAsync(offering, fillsGap: false, cancellationToken);
            var current = Current(offering);
            if (current.Count < 2)
                throw Refuse("One teacher does everything in this offering, so there is nothing to divide.");
            Divide(offering, current, division);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

    public async Task<int> ReplaceAsync(ReplaceTeacherRequest request, CancellationToken cancellationToken = default)
    {
        var offeringId = await OfferingOfAsync(request.AssignmentId, cancellationToken);
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var offering = await LoadForChangeAsync(offeringId, request.RowVersion, cancellationToken);
            await RequirePeriodAsync(offering, fillsGap: true, cancellationToken);
            var old = Find(offering, request.AssignmentId);
            if (Current(offering).Exists(t => t.FacultyId == request.NewFacultyId))
                throw Refuse("This person teaches the offering already. Choose another teacher, or take one off and divide the parts anew.");
            var duties = old.Duties.Where(d => d.EndedAt is null).ToList();
            End(old, request.Reason);
            await unitOfWork.SaveChangesAsync(cancellationToken); // the unique indexes allow the new rows only after the old ones have ended

            var successor = await AddAsync(offering, request.NewFacultyId, request.ApprovalReference, old, cancellationToken);
            foreach (var duty in duties)
                successor.Duties.Add(NewDuty(offering.Id, new TeachingDuty(duty.ComponentType, duty.PaperPart)));
            await handover.MoveAsync(offering.Id, [.. Current(offering).Select(t => t.FacultyId), request.NewFacultyId], request.NewFacultyId, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        return offeringId;
    }

    public async Task<int> EndAsync(EndTeacherRequest request, CancellationToken cancellationToken = default)
    {
        var offeringId = await OfferingOfAsync(request.AssignmentId, cancellationToken);
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var offering = await LoadForChangeAsync(offeringId, request.RowVersion, cancellationToken);
            await RequirePeriodAsync(offering, fillsGap: false, cancellationToken);
            var old = Find(offering, request.AssignmentId);
            End(old, request.Reason);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var left = Current(offering);
            Divide(offering, left, request.Division);
            if (left.Count == 1)
                await handover.MoveAsync(offering.Id, [left[0].FacultyId], left[0].FacultyId, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        return offeringId;
    }

    private async Task<OfferingTeacher> AddAsync(Offering offering, int facultyId, string? approvalReference, OfferingTeacher? replaces, CancellationToken cancellationToken)
    {
        var teacher = await teachers.Query().Include(t => t.Employee).ThenInclude(e => e.UserAccount).SingleOrDefaultAsync(t => t.Id == facultyId, cancellationToken)
            ?? throw Refuse("This teacher does not exist. Choose one from the list.");
        if (OfferingTeacherRule.FindTeacherProblem(teacher, SemesterEnd(offering), clock.Today) is { } problem)
            throw new BusinessRuleException(OfferingTeacherRule.StatusRuleId, problem);
        var assignment = new OfferingTeacher
        {
            OfferingId = offering.Id, FacultyId = facultyId, Faculty = teacher, Replaces = replaces, ReplacesId = replaces?.Id, AssignedAt = clock.Now,
            ApprovalRecordId = string.IsNullOrWhiteSpace(approvalReference) ? null
                : await approvals.RequireAsync(approvalReference, ApprovalTypeCodes.OtherOrder, offering.Section.Batch.Program.DepartmentId, cancellationToken: cancellationToken)
        };
        await assignments.AddAsync(assignment, cancellationToken);
        return assignment;
    }

    /// <summary>Gives every part of a shared offering to one teacher; a duty that moves is ended and written anew (BR-42).</summary>
    private void Divide(Offering offering, List<OfferingTeacher> current, IReadOnlyDictionary<string, int> requested)
    {
        var parts = Parts(offering);
        var division = parts.Where(p => requested.ContainsKey(PartKey(p))).ToDictionary(p => p, p => requested[PartKey(p)]);
        if (OfferingTeacherRule.FindDivisionProblem(parts, division, [.. current.Select(t => t.FacultyId)]) is { } problem)
            throw Refuse(problem);

        var shared = current.Count > 1;
        List<TeachingDuty> kept = [];
        foreach (var teacher in current)
        {
            foreach (var duty in teacher.Duties.Where(d => d.EndedAt is null))
            {
                var part = new TeachingDuty(duty.ComponentType, duty.PaperPart);
                if (shared && division.TryGetValue(part, out var holder) && holder == teacher.FacultyId)
                    kept.Add(part);
                else
                    duty.EndedAt = clock.Now;
            }
        }

        if (!shared)
            return;
        foreach (var (part, holder) in division.Where(d => !kept.Contains(d.Key)))
            current.Single(t => t.FacultyId == holder).Duties.Add(NewDuty(offering.Id, part));
    }

    private OfferingTeacherDuty NewDuty(int offeringId, TeachingDuty part) => new()
    {
        OfferingId = offeringId, ComponentType = part.Component, PaperPart = part.PaperPart, AssignedAt = clock.Now
    };

    private void End(OfferingTeacher assignment, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason is missing. Say why the teacher changes.");
        assignment.EndedAt = clock.Now;
        assignment.EndReason = reason.Trim();
        foreach (var duty in assignment.Duties.Where(d => d.EndedAt is null))
            duty.EndedAt = clock.Now;
    }

    private async Task<Offering> LoadForChangeAsync(int id, string rowVersion, CancellationToken cancellationToken)
    {
        var offering = await LoadAsync(id, forChange: true, cancellationToken);
        await access.RequireForAsync(Permissions.OfferingTeacherManage, offering.Section.Batch.Program.DepartmentId, cancellationToken);
        if (Convert.ToBase64String(offering.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        if (CancelledProblem(offering) is { } problem)
            throw Refuse(problem);
        offerings.Update(offering);
        return offering;
    }

    private async Task<Offering> LoadAsync(int id, bool forChange, CancellationToken cancellationToken)
    {
        var query = offerings.Query().AsSplitQuery().Include(o => o.AcademicTerm).Include(o => o.CurriculumCourse).ThenInclude(c => c.Course)
            .Include(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .Include(o => o.MarkSchemeVersion).ThenInclude(v => v.Components)
            .Include(o => o.Teachers).ThenInclude(t => t.Duties).Include(o => o.Teachers).ThenInclude(t => t.ApprovalRecord)
            .Include(o => o.Teachers).ThenInclude(t => t.Faculty).ThenInclude(f => f.Employee)
            .Include(o => o.Teachers).ThenInclude(t => t.Faculty).ThenInclude(f => f.Department).AsQueryable();
        return await (forChange ? query : query.AsNoTrackingWithIdentityResolution()).SingleOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new NotFoundException("This offering does not exist. Choose one from the list.");
    }

    /// <summary>Who sees the offerings sees their teachers (FAC2, "Permissions").</summary>
    private Task RequireVisibleAsync(Offering offering, CancellationToken cancellationToken) => access.RequireAnyForAsync(
        [Permissions.OfferingView, Permissions.OfferingTeacherManage], offering.Section.Batch.Program.DepartmentId, cancellationToken);

    private async Task RequirePeriodAsync(Offering offering, bool fillsGap, CancellationToken cancellationToken)
    {
        if (await FindPeriodProblemAsync(offering, fillsGap, cancellationToken) is { } problem)
            throw Refuse(problem);
        if (clock.Today > SemesterEnd(offering))
            await access.RequireRoleForAsync(Permissions.OfferingTeacherManage, Roles.DepartmentChairman, offering.Section.Batch.Program.DepartmentId, cancellationToken);
    }

    private async Task<string?> FindPeriodProblemAsync(Offering offering, bool fillsGap, CancellationToken cancellationToken)
    {
        var end = SemesterEnd(offering);
        if (clock.Today <= end)
            return null;
        var isPublished = await results.Query().AnyAsync(r => r.ExamEntryCourse!.OfferingId == offering.Id, cancellationToken);
        var asChairman = await access.FindScopeAsync(Permissions.OfferingTeacherManage, Roles.DepartmentChairman, cancellationToken);
        return OfferingTeacherRule.FindPeriodProblem(end, clock.Today, asChairman.Covers(offering.Section.Batch.Program.DepartmentId), isPublished, fillsGap);
    }

    private async Task<int> OfferingOfAsync(int assignmentId, CancellationToken cancellationToken) =>
        await assignments.Query().Where(t => t.Id == assignmentId).Select(t => (int?)t.OfferingId).SingleOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("This assignment does not exist. Open the offering again.");

    private static OfferingTeacher Find(Offering offering, int assignmentId) =>
        offering.Teachers.SingleOrDefault(t => t.Id == assignmentId && t.EndedAt is null)
        ?? throw Refuse("This assignment has ended already. Open the offering again to see who teaches it now.");

    private static List<OfferingTeacher> Current(Offering offering) => [.. offering.Teachers.Where(t => t.EndedAt is null).OrderBy(t => t.AssignedAt)];

    private static IReadOnlyList<TeachingDuty> Parts(Offering offering) => OfferingTeacherRule.Duties(
        offering.CurriculumCourse.CourseType, offering.MarkSchemeVersion.Components.OrderBy(c => c.SortOrder).Select(c => c.ComponentType));

    private static DateOnly SemesterEnd(Offering offering) =>
        AcademicCalendarRule.Semester(offering.AcademicTerm.CalendarYear, offering.AcademicTerm.SemesterNo).End;

    private static string? CancelledProblem(Offering offering) =>
        offering.Status == OfferingStatus.Active ? null : "This offering is cancelled, so its teachers stay as they are. Set it active again first.";

    private static string PartKey(TeachingDuty part) => part.PaperPart is null ? part.Component.ToString() : $"{part.Component}-{part.PaperPart}";

    private static string PartName(TeachingDuty part) => part.Component switch
    {
        MarkComponentType.ContinuousAssessment => "Continuous assessment",
        MarkComponentType.SemesterFinal => $"Semester final, Part {part.PaperPart}",
        MarkComponentType.LabPerformance => "Lab performance",
        MarkComponentType.FinalLabTest => "Final lab test",
        MarkComponentType.VivaVoce => "Viva voce",
        _ => part.Component.ToString()
    };

    private static string StatusNote(EmployeeStatus status, bool isActive) =>
        !isActive || status == EmployeeStatus.Left ? " (left)" : status == EmployeeStatus.OnLeave ? " (on leave)" : "";

    private static BusinessRuleException Refuse(string message) => new(OfferingTeacherRule.RuleId, message);
}
