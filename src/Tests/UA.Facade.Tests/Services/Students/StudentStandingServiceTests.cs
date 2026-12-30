using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Students;
using UA.Facade.Implementation.Administration;
using UA.Facade.Implementation.Students;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Students;

/// <summary>
/// The status and the section of a student (FR-STU-03, FR-STU-05, FR-STU-06). Today is 10 January 2027. Section A holds 2 students and
/// 1 more by the tolerance; the batch also has section B, and another batch has section X.
/// </summary>
public class StudentStandingServiceTests
{
    private const int Cse = 1;
    private const string Id = "24101001";
    private static readonly string Stamp = Convert.ToBase64String([1]);
    private static readonly DateOnly Today = new(2027, 1, 10);

    private readonly FakeUser _user = new(50, new HeldRole(Roles.Registrar));
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IApprovalReferenceService _approvals = Substitute.For<IApprovalReferenceService>();
    private readonly INotificationQueue _notifications = Substitute.For<INotificationQueue>();
    private readonly IConfigurationParameterService _parameters = Substitute.For<IConfigurationParameterService>();
    private readonly List<Student> _students = [];
    private readonly List<StudentStatusHistory> _statuses = [];
    private readonly List<StudentPlacement> _placements = [];
    private readonly List<Section> _sections = [];
    private readonly List<Batch> _batches = [];
    private readonly List<UserAccount> _accounts = [];
    private readonly List<RolePermission> _matrix =
    [
        Grant(Roles.Registrar, RoleScopeType.University, Permissions.StudentStatusChange), Grant(Roles.ControllerOfExaminations, RoleScopeType.University, Permissions.StudentStatusChange),
        Grant(Roles.DepartmentCoordinator, RoleScopeType.Department, Permissions.StudentSectionChange),
        Grant(Roles.DepartmentChairman, RoleScopeType.Department, Permissions.StudentSectionChange), // given in the matrix by mistake: even then refused
        Grant(Roles.Accountant, RoleScopeType.University, Permissions.StudentStatusChange)
    ];
    private readonly IRepository<Batch> _batchRepository;

    public StudentStandingServiceTests()
    {
        _parameters.GetIntAsync(ParameterCodes.SectionOverflowTolerance, Cse, Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(1);
        _approvals.RequireAsync("REG-STAT-2027-0001", ApprovalTypeCodes.StudentStatusChange, Cse, null, Arg.Any<CancellationToken>()).Returns(77);
        _approvals.RequireAsync("CSE-SECT-2027-0001", ApprovalTypeCodes.SectionChange, Cse, ApprovingBodyCodes.DepartmentChairman, Arg.Any<CancellationToken>()).Returns(88);
        _approvals.RequireAsync("WRONG", Arg.Any<string>(), Cse, Arg.Any<string?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new BusinessRuleException("BR-41", "no"));
        var program = new Program { Id = 1, DepartmentId = Cse };
        _batches.Add(new Batch { Id = 1, AdmissionYear = 2024, Program = program });
        _batches.Add(new Batch { Id = 2, AdmissionYear = 2025, Program = program });
        _sections.AddRange([SectionOf(1, "A", 0), SectionOf(2, "B", 0), SectionOf(3, "X", 1)]);
        AddStudent(Id);
        _batchRepository = _batches.AsRepository();

        Section SectionOf(int id, string name, int batch) => new() { Id = id, Name = name, Capacity = 2, BatchId = _batches[batch].Id, Batch = _batches[batch] };
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Student TheStudent => _students[0];

    private StudentStatusService Status => new(_students.AsRepository(), _statuses.AsRepository(), _placements.AsRepository(), _sections.AsRepository(), _accounts.AsRepository(),
        Seats, NoRegistrations.Book(new FixedClock()), _approvals, _notifications, Access, new FixedClock(), _unitOfWork);

    private StudentSectionService Sections => new(_students.AsRepository(), _placements.AsRepository(), _sections.AsRepository(), Seats, NoRegistrations.Book(new FixedClock()),
        _approvals, Access, new FixedClock(), _unitOfWork);

    private SectionSeatKeeper Seats => new(_students.AsRepository(), _sections.AsRepository(), _batchRepository, _parameters);

    private AccessService Access => new(_matrix.AsRepository(), _user, new AuditContext());

    [Fact]
    public async Task FRSTU03_A_suspension_is_saved_with_its_decision_and_the_student_is_told()
    {
        await Status.ChangeAsync(Suspend(), Token);

        var row = _statuses[^1];
        Assert.Equal((StudentStatus.Active, StudentStatus.Suspended, Today, new DateOnly(2027, 6, 30), (short)2027, (byte)2, 77, "Unfair means"),
            (row.OldStatus!.Value, row.NewStatus, row.EffectiveDate, row.SuspendedUntil!.Value, row.ReturnYear!.Value, row.ReturnSemester!.Value, row.ApprovalRecordId!.Value, row.Reason));
        Assert.Equal(StudentStatus.Suspended, TheStudent.Status);
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
        await _notifications.Received(1).EnqueueAsync(Arg.Is<UserAccount>(a => a.UserName == Id), NotificationEventCodes.StudentStatusChanged, $"Status:{Id}:2",
            Arg.Is<IReadOnlyDictionary<string, string>>(v => v["Status"] == "Suspended" && v["Date"] == "10 Jan 2027"), null, Token);
    }

    [Fact]
    public async Task BR41_A_change_without_a_valid_decision_or_reason_is_refused()
    {
        await RefusedAsync("BR-44", () => Status.ChangeAsync(Suspend() with { Decision = Decision(" ") }, Token));
        await RefusedAsync("BR-41", () => Status.ChangeAsync(Suspend() with { Decision = Decision("WRONG") }, Token));
        await RefusedAsync("BR-44", () => Status.ChangeAsync(Suspend() with { Decision = Decision("REG-STAT-2027-0001") with { Reason = " " } }, Token));
        await RefusedAsync("BR-44", () => Status.ChangeAsync(Suspend() with { Status = "Asleep" }, Token));
        Assert.Equal((StudentStatus.Active, 1), (TheStudent.Status, _statuses.Count));
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(Token);
    }

    [Theory]
    [InlineData(Roles.ControllerOfExaminations)]
    [InlineData(Roles.Accountant)] // even with the permission
    [InlineData(Roles.DepartmentCoordinator)]
    public async Task BR44_Only_the_Registrar_suspends(string role)
    {
        Be(role, role == Roles.DepartmentCoordinator ? Cse : null);

        await Assert.ThrowsAsync<AccessDeniedException>(() => Status.ChangeAsync(Suspend(), Token));
    }

    [Fact]
    public async Task SR12_A_change_on_an_old_version_of_the_student_is_refused() =>
        await Assert.ThrowsAsync<ConcurrencyException>(() => Status.ChangeAsync(
            Suspend() with { Decision = Decision("REG-STAT-2027-0001") with { RowVersion = Convert.ToBase64String([9]) } }, Token));

    [Fact]
    public async Task BR42_A_correction_adds_a_row_and_keeps_the_status()
    {
        await Status.ChangeAsync(Suspend(), Token);
        _notifications.ClearReceivedCalls();

        await Status.CorrectAsync(new CorrectStudentStatusRequest(2, Suspend() with { SuspendedUntil = new(2027, 12, 31), ReturnYear = 2028, ReturnSemester = 1 }), Token);

        Assert.Equal((3, 2, StudentStatus.Active, new DateOnly(2027, 12, 31)), (_statuses.Count, _statuses[^1].CorrectsId!.Value, _statuses[^1].OldStatus!.Value, _statuses[^1].SuspendedUntil!.Value));
        Assert.Equal(new DateOnly(2027, 6, 30), _statuses[1].SuspendedUntil);
        await _notifications.DidNotReceiveWithAnyArgs().EnqueueAsync(default!, default!, default!, default!, default, Token);
    }

    [Fact]
    public async Task BR42_The_wrong_first_status_of_a_migrated_student_becomes_the_right_one()
    {
        TheStudent.ImportBatchId = 5;
        Assert.True(Assert.Single((await Status.GetFormAsync(Id, Token)).Correctable).MayChangeStatus);

        await Status.CorrectAsync(new CorrectStudentStatusRequest(1, new StudentStatusRequest(Decision("REG-STAT-2027-0001"), "Withdrawn", new(2026, 5, 1), null, null, null)), Token);

        Assert.Equal((StudentStatus.Withdrawn, null, 1), (TheStudent.Status, _statuses[^1].OldStatus, _statuses[^1].CorrectsId!.Value));
        // Graduated belongs to the Controller, also as a correction (BR-44).
        await Assert.ThrowsAsync<AccessDeniedException>(() => Status.CorrectAsync(new CorrectStudentStatusRequest(2,
            new StudentStatusRequest(Decision("REG-STAT-2027-0001"), "Graduated", new(2026, 5, 1), null, null, null)), Token));
    }

    [Fact]
    public async Task BR42_Taking_back_restores_the_earlier_status_and_its_seat()
    {
        await Status.ChangeAsync(Expel(), Token);

        await Status.TakeBackAsync(new TakeBackStatusRequest(Decision("REG-STAT-2027-0001"), null, null), Token);

        Assert.Equal((StudentStatus.Active, 2, StudentStatus.Expelled, Today), (TheStudent.Status, _statuses[^1].ReversesId!.Value, _statuses[^1].OldStatus!.Value, _statuses[^1].EffectiveDate));
        _batchRepository.Received(1).Update(_batches[0]); // the seat (BR-03)
        await RefusedAsync("BR-44", () => Status.TakeBackAsync(new TakeBackStatusRequest(Decision("REG-STAT-2027-0001"), null, null), Token));
    }

    [Fact]
    public async Task BR03_The_batch_is_read_before_the_seats_are_counted_so_that_a_parallel_change_conflicts()
    {
        var order = new List<string>();
        var students = Substitute.For<IRepository<Student>>();
        students.Query().Returns(_ => { order.Add("count"); return _students.AsRepository().Query(); });
        var batches = Substitute.For<IRepository<Batch>>();
        batches.Query().Returns(_ => { order.Add("batch"); return _batches.AsRepository().Query(); });

        await new SectionSeatKeeper(students, _sections.AsRepository(), batches, _parameters).TakeAsync(_sections[0], Cse, Id, Token);

        Assert.Equal(["batch", "count"], order);
        batches.Received(1).Update(_batches[0]);
    }

    [Fact]
    public async Task BR03_When_the_section_is_full_by_then_the_student_comes_back_to_another_one_with_the_Chairmans_approval()
    {
        await Status.ChangeAsync(Expel(), Token);
        for (var roll = 2; roll <= 4; roll++)
            AddStudent($"2410100{roll}");
        var decision = Decision("REG-STAT-2027-0001");

        var form = (await Status.GetFormAsync(Id, Token)).TakeBack!;
        Assert.Equal((true, "B"), (form.NeedsSection, Assert.Single(form.FreeSections).Name));
        await RefusedAsync("BR-03", () => Status.TakeBackAsync(new TakeBackStatusRequest(decision, null, null), Token));
        await RefusedAsync("FR-STU-06", () => Status.TakeBackAsync(new TakeBackStatusRequest(decision, 2, null), Token));
        await RefusedAsync("FR-STU-06", () => Status.TakeBackAsync(new TakeBackStatusRequest(decision, 3, "CSE-SECT-2027-0001"), Token));
        Assert.Equal(2, _statuses.Count);

        await Status.TakeBackAsync(new TakeBackStatusRequest(decision, 2, " CSE-SECT-2027-0001 "), Token);

        Assert.Equal((StudentStatus.Active, 2), (TheStudent.Status, TheStudent.SectionId));
        Assert.Equal((PlacementCause.SectionChange, 2, 88, Today), (_placements[^1].Cause, _placements[^1].SectionId, _placements[^1].ApprovalRecordId!.Value, _placements[^1].StartDate));
    }

    [Fact]
    public async Task FRSTU06_The_registrar_moves_nobody_who_has_a_seat_in_the_old_section()
    {
        await Status.ChangeAsync(Suspend(), Token); // keeps the seat, so a full section does not matter
        AddStudent("24101002");
        AddStudent("24101003");

        await RefusedAsync("FR-STU-06", () => Status.TakeBackAsync(new TakeBackStatusRequest(Decision("REG-STAT-2027-0001"), 2, "CSE-SECT-2027-0001"), Token));
    }

    [Fact]
    public async Task FRSTU06_The_Coordinator_moves_a_student_with_the_approval_of_the_Chairman()
    {
        Be(Roles.DepartmentCoordinator, Cse);
        Assert.Equal(["B"], (await Sections.GetFormAsync(Id, Token)).Others.Select(s => s.Name));

        await Sections.ChangeAsync(new ChangeSectionRequest(Decision("CSE-SECT-2027-0001"), 2, new(2027, 1, 5)), Token);

        Assert.Equal((2, 2, new DateOnly(2027, 1, 5), 88), (TheStudent.SectionId, _placements[^1].SectionId, _placements[^1].StartDate, _placements[^1].ApprovalRecordId!.Value));
        _batchRepository.Received(1).Update(_batches[0]);
        await _unitOfWork.Received(1).SaveChangesAsync(Token);

        _placements[^1].Section = _sections[1];
        await Sections.CorrectDateAsync(new CorrectSectionDateRequest(Decision("CSE-SECT-2027-0001"), 2, new(2027, 1, 7)), Token);
        Assert.Equal((2, 2, PlacementCause.SectionChange, new DateOnly(2027, 1, 7)), (_placements[^1].CorrectsId!.Value, _placements[^1].SectionId, _placements[^1].Cause, _placements[^1].StartDate));
        Assert.Equal(2, TheStudent.SectionId);
    }

    [Fact]
    public async Task FRSTU06_A_move_needs_the_approval_a_reason_a_seat_and_the_same_batch()
    {
        Be(Roles.DepartmentCoordinator, Cse);
        var right = new ChangeSectionRequest(Decision("CSE-SECT-2027-0001"), 2, Today);

        await RefusedAsync("FR-STU-06", () => Sections.ChangeAsync(right with { Decision = Decision("") }, Token));
        await RefusedAsync("BR-41", () => Sections.ChangeAsync(right with { Decision = Decision("WRONG") }, Token));
        await RefusedAsync("FR-STU-06", () => Sections.ChangeAsync(right with { Decision = right.Decision with { Reason = "" } }, Token));
        await RefusedAsync("FR-STU-06", () => Sections.ChangeAsync(right with { SectionId = 3 }, Token));
        await Assert.ThrowsAsync<NotFoundException>(() => Sections.ChangeAsync(right with { SectionId = 99 }, Token));
        for (var roll = 41; roll <= 43; roll++)
            AddStudent($"241010{roll}", section: 2);
        await RefusedAsync("BR-03", () => Sections.ChangeAsync(right, Token));
        Assert.Equal(1, TheStudent.SectionId);

        _students[^1].Status = StudentStatus.AwaitingReadmission; // no longer takes a seat
        await Sections.ChangeAsync(right, Token);
        Assert.Equal(2, TheStudent.SectionId);
    }

    [Theory]
    [InlineData(Roles.Registrar, null)]
    [InlineData(Roles.DepartmentChairman, Cse)] // approves, but does not enter it (BR-43)
    [InlineData(Roles.DepartmentCoordinator, 2)] // of another department (SR-04)
    public async Task FRSTU06_Nobody_but_the_Coordinator_of_the_department_moves_a_student(string role, int? departmentId)
    {
        Be(role, departmentId);

        await Assert.ThrowsAsync<AccessDeniedException>(() => Sections.GetFormAsync(Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Sections.ChangeAsync(new ChangeSectionRequest(Decision("CSE-SECT-2027-0001"), 2, Today), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Sections.CorrectDateAsync(new CorrectSectionDateRequest(Decision("CSE-SECT-2027-0001"), 1, Today), Token));
    }

    [Fact]
    public async Task FRSTU03_The_form_offers_only_what_this_office_may_do()
    {
        await Status.ChangeAsync(Suspend(), Token);
        var form = await Status.GetFormAsync(Id, Token);
        Assert.Equal((["StudentshipCancelled", "Expelled"], "Suspended", "Active", false),
            (form.Next.ToArray(), Assert.Single(form.Correctable).Status, form.TakeBack!.Restored, form.TakeBack.NeedsSection), new FormComparer());

        Be(Roles.ControllerOfExaminations, null);
        form = await Status.GetFormAsync(Id, Token);
        Assert.Equal((0, 0, null), (form.Next.Count, form.Correctable.Count, form.TakeBack));
    }

    private sealed class FormComparer : IEqualityComparer<(string[], string, string, bool)>
    {
        public bool Equals((string[], string, string, bool) x, (string[], string, string, bool) y) =>
            x.Item1.SequenceEqual(y.Item1) && (x.Item2, x.Item3, x.Item4) == (y.Item2, y.Item3, y.Item4);

        public int GetHashCode((string[], string, string, bool) obj) => obj.Item2.GetHashCode(StringComparison.Ordinal);
    }

    private static StudentDecisionRequest Decision(string referenceNo) => new(Id, Stamp, referenceNo, " Unfair means ");

    private static StudentStatusRequest Suspend() => new(Decision("REG-STAT-2027-0001"), "Suspended", Today, new DateOnly(2027, 6, 30), 2027, 2);

    private static StudentStatusRequest Expel() => new(Decision("REG-STAT-2027-0001"), "Expelled", Today, null, null, null);

    private void Be(string role, int? departmentId) => _user.HeldRoles = [new HeldRole(role, departmentId)];

    private static async Task RefusedAsync(string ruleId, Func<Task> action) => Assert.Equal(ruleId, (await Assert.ThrowsAsync<BusinessRuleException>(action)).RuleId);

    private void AddStudent(string id, int section = 1)
    {
        var account = new UserAccount { Id = _accounts.Count + 1, UserName = id };
        _accounts.Add(account);
        _students.Add(new Student
        {
            StudentId = id, UserAccountId = account.Id, SectionId = section, Section = _sections[section - 1], EarlierReadmissions = 0, Gender = Gender.Female, NameEnglish = id, RowVersion = [1]
        });
        if (id != Id)
            return;
        _statuses.Add(new StudentStatusHistory { Id = 1, StudentId = id, NewStatus = StudentStatus.Active, EffectiveDate = new DateOnly(2024, 1, 8) });
        _placements.Add(new StudentPlacement { Id = 1, StudentId = id, SectionId = 1, Section = _sections[0], Cause = PlacementCause.Migration, StartDate = new DateOnly(2024, 1, 8) });
    }

    private static RolePermission Grant(string role, RoleScopeType scope, string permission) => new()
    {
        Role = new Role { Code = role, ScopeType = scope }, Permission = new Permission { Code = permission }, IsAllowed = true
    };
}
