using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Students;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Students;
using UA.Facade.Rules.Students;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Students;

/// <summary>FR-STU-05, FR-STU-06, BR-03. The placement and the section of the student are saved together (SR-12).</summary>
internal sealed class StudentSectionService(
    IRepository<Student> students, IRepository<StudentPlacement> placements, IRepository<Section> sections, SectionSeatKeeper seats, RegistrationBook registrations,
    IApprovalReferenceService approvals, IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IStudentSectionService
{
    public async Task<StudentSectionFormDto> GetFormAsync(string studentId, CancellationToken cancellationToken = default)
    {
        var departmentId = await RequireAsync(studentId, cancellationToken);
        var student = await students.Query().AsNoTracking().Include(s => s.Section).ThenInclude(s => s.Batch).SingleAsync(s => s.StudentId == studentId, cancellationToken);
        var rows = await HistoryOfAsync(studentId, cancellationToken);
        var others = SectionChangeRule.MayMove(student.Status)
            ? (await seats.FindAsync(student.Section.BatchId, departmentId, cancellationToken)).Where(s => s.Id != student.SectionId)
            : [];
        return new StudentSectionFormDto(
            studentId, Convert.ToBase64String(student.RowVersion), student.NameEnglish, student.Section.Batch.AdmissionYear, student.Section.Name,
            StudentHistory.PlacementInForce(rows)!.StartDate, [.. others],
            [
                .. StudentHistory.Standing(rows).Where(r => SectionChangeRule.IsCorrectable(rows, r)).Reverse()
                    .Select(r => new PlacementEntryDto(r.Id, r.Section.Name, r.StartDate))
            ]);
    }

    public async Task ChangeAsync(ChangeSectionRequest request, CancellationToken cancellationToken = default)
    {
        var (student, departmentId, rows) = await LoadAsync(request.Decision, cancellationToken);
        var section = await sections.Query().AsNoTracking().SingleOrDefaultAsync(s => s.Id == request.SectionId, cancellationToken)
            ?? throw new NotFoundException("This section does not exist. Choose one from the list.");
        var batchId = await sections.Query().Where(s => s.Id == student.SectionId).Select(s => s.BatchId).SingleAsync(cancellationToken);
        if (SectionChangeRule.FindMoveProblem(rows, student.Status, section.Id, section.BatchId == batchId, request.StartDate, clock.Today) is { } problem)
            throw Refuse(problem);

        await seats.TakeAsync(section, departmentId, student.StudentId, cancellationToken);
        await AddAsync(student.StudentId, departmentId, request.Decision, section.Id, request.StartDate, corrects: null, cancellationToken);
        student.SectionId = section.Id;
        await registrations.FollowSectionAsync(student, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task CorrectDateAsync(CorrectSectionDateRequest request, CancellationToken cancellationToken = default)
    {
        var (student, departmentId, rows) = await LoadAsync(request.Decision, cancellationToken);
        var wrong = rows.SingleOrDefault(r => r.Id == request.EntryId) ?? throw new NotFoundException("This entry does not exist. Open the student again.");
        if (SectionChangeRule.FindCorrectionProblem(rows, wrong, request.StartDate, clock.Today) is { } problem)
            throw Refuse(problem);

        await AddAsync(student.StudentId, departmentId, request.Decision, wrong.SectionId, request.StartDate, wrong.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>FR-STU-06: only the Coordinator, whatever the permission matrix allows to others.</summary>
    private async Task<int> RequireAsync(string studentId, CancellationToken cancellationToken)
    {
        var departmentId = await students.DepartmentOfAsync(studentId, cancellationToken);
        await access.RequireRoleForAsync(Permissions.StudentSectionChange, Roles.DepartmentCoordinator, departmentId, cancellationToken);
        return departmentId;
    }

    private async Task<(Student Student, int DepartmentId, List<StudentPlacement> Rows)> LoadAsync(StudentDecisionRequest decision, CancellationToken cancellationToken)
    {
        var departmentId = await RequireAsync(decision.StudentId, cancellationToken);
        var student = await students.LoadForChangeAsync(decision.StudentId, decision.RowVersion, cancellationToken);
        return (student, departmentId, await HistoryOfAsync(decision.StudentId, cancellationToken));
    }

    private Task<List<StudentPlacement>> HistoryOfAsync(string studentId, CancellationToken cancellationToken) =>
        placements.Query().AsNoTracking().Include(p => p.Section).Where(p => p.StudentId == studentId).ToListAsync(cancellationToken);

    private async Task AddAsync(
        string studentId, int departmentId, StudentDecisionRequest decision, int sectionId, DateOnly startDate, int? corrects, CancellationToken cancellationToken)
    {
        var reason = string.IsNullOrWhiteSpace(decision.Reason) ? throw Refuse("The reason is missing. Enter why the section changes.") : decision.Reason.Trim();
        if (reason.Length > 500)
            throw Refuse("The reason is too long. Use at most 500 characters.");
        if (string.IsNullOrWhiteSpace(decision.ApprovalReferenceNo))
            throw Refuse("A section change needs the approval of the Department Chairman. Enter its reference number (type SECT).");
        await placements.AddAsync(new StudentPlacement
        {
            StudentId = studentId, SectionId = sectionId, Cause = PlacementCause.SectionChange, StartDate = startDate, Reason = reason, CorrectsId = corrects,
            ApprovalRecordId = await approvals.RequireAsync(
                decision.ApprovalReferenceNo, ApprovalTypeCodes.SectionChange, departmentId, ApprovingBodyCodes.DepartmentChairman, cancellationToken)
        }, cancellationToken);
    }

    private static BusinessRuleException Refuse(string message) => new(SectionChangeRule.RuleId, message);
}
