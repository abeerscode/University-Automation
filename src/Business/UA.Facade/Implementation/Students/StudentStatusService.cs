using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Students;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Students;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Students;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Students;

/// <summary>FR-STU-03, BR-44. The row of the history and the status of the student are saved together (SR-11, SR-12).</summary>
internal sealed class StudentStatusService(
    IRepository<Student> students, IRepository<StudentStatusHistory> statuses, IRepository<StudentPlacement> placements, IRepository<Section> sections,
    IRepository<UserAccount> accounts, SectionSeatKeeper seats, RegistrationBook registrations, IApprovalReferenceService approvals, INotificationQueue notifications, IAccessService access,
    IClock clock, IUnitOfWork unitOfWork) : IStudentStatusService
{
    public async Task<StudentStatusFormDto> GetFormAsync(string studentId, CancellationToken cancellationToken = default)
    {
        var departmentId = await students.DepartmentOfAsync(studentId, cancellationToken);
        await access.RequireForAsync(Permissions.StudentStatusChange, departmentId, cancellationToken);
        var isRegistrar = await HoldsAsync(Roles.Registrar, departmentId, cancellationToken);
        var isController = await HoldsAsync(Roles.ControllerOfExaminations, departmentId, cancellationToken);

        var student = await students.Query().AsNoTracking().Include(s => s.Section).SingleAsync(s => s.StudentId == studentId, cancellationToken);
        var rows = await HistoryOfAsync(studentId, cancellationToken);
        var isMigrated = student.ImportBatchId is not null;
        var current = StudentHistory.StatusInForce(rows)!;

        StatusTakeBackDto? takeBack = null;
        if (StudentStatusRule.FindReversalProblem(rows) is null && Holds(StudentStatusRule.OfficeFor(current.NewStatus)))
        {
            var needsSection = false;
            IReadOnlyList<SectionSeatsDto> free = [];
            if (TakesSeatAgain(current.NewStatus, current.OldStatus!.Value))
            {
                var all = await seats.FindAsync(student.Section.BatchId, departmentId, cancellationToken);
                needsSection = all.Single(s => s.Id == student.SectionId).IsFull;
                free = needsSection ? [.. all.Where(s => !s.IsFull)] : [];
            }
            takeBack = new StatusTakeBackDto(current.NewStatus.ToString(), current.EffectiveDate, current.OldStatus!.Value.ToString(), needsSection, free);
        }

        return new StudentStatusFormDto(
            studentId, Convert.ToBase64String(student.RowVersion), student.NameEnglish, student.Status.ToString(), current.EffectiveDate,
            isRegistrar ? [.. StudentStatusRule.NextByDecision(student.Status).Select(s => s.ToString())] : [],
            [
                .. StudentHistory.Standing(rows).Where(r => StudentStatusRule.IsCorrectable(rows, r, isMigrated))
                    .Select(r => (Row: r, Any: StudentStatusRule.MayCorrectStatusItself(rows, r, isMigrated)))
                    .Where(r => r.Any || Holds(StudentStatusRule.OfficeFor(r.Row.NewStatus))).Reverse()
                    .Select(r => new StatusEntryDto(r.Row.Id, r.Row.NewStatus.ToString(), r.Row.EffectiveDate, r.Row.SuspendedUntil, r.Row.ReturnYear, r.Row.ReturnSemester, r.Any))
            ],
            takeBack);

        bool Holds(string role) => role == Roles.Registrar ? isRegistrar : isController;
    }

    public async Task ChangeAsync(StudentStatusRequest request, CancellationToken cancellationToken = default)
    {
        var values = Read(request);
        var (student, departmentId) = await LoadAsync(request.Decision, StudentStatusRule.OfficeFor(values.Status), cancellationToken);
        var rows = await HistoryOfAsync(student.StudentId, cancellationToken);
        if (StudentStatusRule.FindChangeProblem(rows, values, clock.Today) is { } problem)
            throw Refuse(problem);

        await AddAsync(student, departmentId, request.Decision, values, student.Status, corrects: null, reverses: null, cancellationToken);
        await SetStatusAsync(student, values, request.Decision, rows.Count, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task CorrectAsync(CorrectStudentStatusRequest request, CancellationToken cancellationToken = default)
    {
        var values = Read(request.Right);
        var studentId = request.Right.Decision.StudentId;
        var rows = await HistoryOfAsync(studentId, cancellationToken);
        var wrong = rows.SingleOrDefault(r => r.Id == request.EntryId);
        var (student, departmentId) = await LoadAsync(
            request.Right.Decision, StudentStatusRule.OfficeForCorrection(wrong?.NewStatus ?? values.Status, values.Status), cancellationToken);
        if (wrong is null)
            throw new NotFoundException("This entry does not exist. Open the student again.");
        var joined = await placements.Query().Where(p => p.StudentId == studentId && p.CorrectsId == null).OrderBy(p => p.Id).Select(p => p.StartDate).FirstAsync(cancellationToken);
        if (StudentStatusRule.FindCorrectionProblem(rows, wrong, values, student.ImportBatchId is not null, joined, clock.Today) is { } problem)
            throw Refuse(problem);

        if (TakesSeatAgain(wrong.NewStatus, values.Status))
            await seats.TakeAsync(await SectionAsync(student.SectionId, cancellationToken), departmentId, student.StudentId, cancellationToken);
        await AddAsync(student, departmentId, request.Right.Decision, values, wrong.OldStatus, corrects: wrong.Id, reverses: null, cancellationToken);
        if (values.Status != wrong.NewStatus)
            await SetStatusAsync(student, values, request.Right.Decision, rows.Count, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task TakeBackAsync(TakeBackStatusRequest request, CancellationToken cancellationToken = default)
    {
        var rows = await HistoryOfAsync(request.Decision.StudentId, cancellationToken);
        var wrong = StudentHistory.StatusInForce(rows) ?? throw StudentQueries.NotFound();
        var (student, departmentId) = await LoadAsync(request.Decision, StudentStatusRule.OfficeFor(wrong.NewStatus), cancellationToken);
        if (StudentStatusRule.FindReversalProblem(rows) is { } problem)
            throw Refuse(problem);

        var values = StudentStatusRule.Restored(rows);
        if (request.SectionId is { } sectionId && sectionId != student.SectionId)
            await MoveAsync(student, departmentId, sectionId, values.Status, request, cancellationToken);
        else if (TakesSeatAgain(wrong.NewStatus, values.Status))
            await seats.TakeAsync(await SectionAsync(student.SectionId, cancellationToken), departmentId, student.StudentId, cancellationToken);
        await AddAsync(student, departmentId, request.Decision, values, wrong.NewStatus, corrects: null, reverses: wrong.Id, cancellationToken);
        await SetStatusAsync(student, values, request.Decision, rows.Count, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// The old section was filled while the wrong status held, so the student goes to another one of the batch in the same step, with
    /// the approval of the Chairman (STU1). As long as the old section has a seat, only the Coordinator changes it (FR-STU-06).
    /// </summary>
    private async Task MoveAsync(
        Student student, int departmentId, int sectionId, StudentStatus status, TakeBackStatusRequest request, CancellationToken cancellationToken)
    {
        var old = await SectionAsync(student.SectionId, cancellationToken);
        if (!TakesSeatAgain(student.Status, status) || !(await seats.FindAsync(old.BatchId, departmentId, cancellationToken)).Single(s => s.Id == old.Id).IsFull)
            throw new BusinessRuleException(SectionChangeRule.RuleId,
                $"The student has a seat in section {old.Name} and stays there. Leave the section empty. The Department Coordinator can move the student afterwards.");
        var referenceNo = Clean(request.SectionApprovalReferenceNo)
            ?? throw new BusinessRuleException(SectionChangeRule.RuleId, "Another section needs the approval of the Department Chairman. Enter its reference number (type SECT).");
        var section = await SectionAsync(sectionId, cancellationToken);
        var rows = await placements.Query().AsNoTracking().Where(p => p.StudentId == student.StudentId).ToListAsync(cancellationToken);
        if (SectionChangeRule.FindMoveProblem(rows, status, sectionId, section.BatchId == old.BatchId, clock.Today, clock.Today) is { } problem)
            throw new BusinessRuleException(SectionChangeRule.RuleId, problem);

        await seats.TakeAsync(section, departmentId, student.StudentId, cancellationToken);
        await placements.AddAsync(new StudentPlacement
        {
            StudentId = student.StudentId, SectionId = sectionId, Cause = PlacementCause.SectionChange, StartDate = clock.Today, Reason = ReasonOf(request.Decision),
            ApprovalRecordId = await approvals.RequireAsync(
                referenceNo, ApprovalTypeCodes.SectionChange, departmentId, ApprovingBodyCodes.DepartmentChairman, cancellationToken)
        }, cancellationToken);
        student.SectionId = sectionId;
    }

    /// <summary>BR-44: the office itself is needed, whatever the permission matrix allows to others.</summary>
    private async Task<(Student Student, int DepartmentId)> LoadAsync(StudentDecisionRequest decision, string office, CancellationToken cancellationToken)
    {
        var departmentId = await students.DepartmentOfAsync(decision.StudentId, cancellationToken);
        await access.RequireRoleForAsync(Permissions.StudentStatusChange, office, departmentId, cancellationToken);
        return (await students.LoadForChangeAsync(decision.StudentId, decision.RowVersion, cancellationToken), departmentId);
    }

    private async Task<bool> HoldsAsync(string role, int departmentId, CancellationToken cancellationToken) =>
        (await access.FindScopeAsync(Permissions.StudentStatusChange, role, cancellationToken)).Covers(departmentId);

    private Task<List<StudentStatusHistory>> HistoryOfAsync(string studentId, CancellationToken cancellationToken) =>
        statuses.Query().AsNoTracking().Where(h => h.StudentId == studentId).ToListAsync(cancellationToken);

    /// <summary>Read without tracking, so that writing the batch does not write its sections as well.</summary>
    private async Task<Section> SectionAsync(int sectionId, CancellationToken cancellationToken) =>
        await sections.Query().AsNoTracking().SingleOrDefaultAsync(s => s.Id == sectionId, cancellationToken)
        ?? throw new NotFoundException("This section does not exist. Choose one from the list.");

    private async Task AddAsync(Student student, int departmentId, StudentDecisionRequest decision, StatusValues values, StudentStatus? old, int? corrects, int? reverses,
        CancellationToken cancellationToken) =>
        await statuses.AddAsync(new StudentStatusHistory
        {
            StudentId = student.StudentId, OldStatus = old, NewStatus = values.Status, EffectiveDate = values.EffectiveDate, SuspendedUntil = values.SuspendedUntil,
            ReturnYear = (short?)values.ReturnYear, ReturnSemester = (byte?)values.ReturnSemester, CorrectsId = corrects, ReversesId = reverses, Reason = ReasonOf(decision),
            ApprovalRecordId = await approvals.RequireAsync(
                Clean(decision.ApprovalReferenceNo) ?? throw Refuse("Every change of a status needs a paper decision. Enter its reference number (type STAT)."),
                ApprovalTypeCodes.StudentStatusChange, departmentId, cancellationToken: cancellationToken)
        }, cancellationToken);

    /// <summary>The registration of the running semester follows in the same save (FR-STU-04). Also tells the student (Section 12.2). The number of rows makes the key of the message unique for each change.</summary>
    private async Task SetStatusAsync(Student student, StatusValues values, StudentDecisionRequest decision, int earlierRows, CancellationToken cancellationToken)
    {
        student.Status = values.Status;
        await registrations.FollowStatusAsync(student, $"The student is {StudentStatusText.Of(values.Status)}. {ReasonOf(decision)}", cancellationToken);
        var account = await accounts.Query().AsNoTracking().SingleAsync(a => a.Id == student.UserAccountId, cancellationToken);
        await notifications.EnqueueAsync(account, NotificationEventCodes.StudentStatusChanged, $"Status:{student.StudentId}:{earlierRows + 1}",
            new Dictionary<string, string> { ["Status"] = StudentStatusText.Of(values.Status), ["Date"] = DateText.Show(values.EffectiveDate) },
            cancellationToken: cancellationToken);
    }

    private static bool TakesSeatAgain(StudentStatus from, StudentStatus to) => !SectionSeats.Counts(from) && SectionSeats.Counts(to);

    private static StatusValues Read(StudentStatusRequest request) =>
        Enum.TryParse<StudentStatus>(request.Status, out var status) && Enum.IsDefined(status)
            ? new StatusValues(status, request.EffectiveDate, request.SuspendedUntil, request.ReturnYear, request.ReturnSemester)
            : throw Refuse("This status does not exist. Choose one from the list.");

    private static string ReasonOf(StudentDecisionRequest decision) => Clean(decision.Reason) switch
    {
        null => throw Refuse("The reason is missing. Enter what the decision says."),
        { Length: > 500 } => throw Refuse("The reason is too long. Use at most 500 characters."),
        var reason => reason
    };

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static BusinessRuleException Refuse(string message) => new(StudentStatusRule.RuleId, message);
}
