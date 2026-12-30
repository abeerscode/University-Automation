using NSubstitute;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.DTO.Finance;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Interface.Faculty;
using UA.Facade.Interface.Finance;
using UA.Facade.Tests.Fakes;
using UA.Framework.Common;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Common;

public class DashboardServiceTests
{
    private readonly FixedClock _clock = new();
    private readonly FakeUser _user = new(1, new HeldRole(Roles.SystemAdministrator));
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IBackupService _backups = Substitute.For<IBackupService>();
    private readonly IAuditLogService _auditLog = Substitute.For<IAuditLogService>();
    private readonly INoticeBoardService _noticeBoard = Substitute.For<INoticeBoardService>();
    private readonly INoticeService _notices = Substitute.For<INoticeService>();
    private readonly List<Student> _students = [];
    private readonly Dictionary<(string Permission, string Role), AccessScopeDto> _scopes = [];
    private readonly List<UserAccount> _accounts = [];
    private readonly List<NotificationDelivery> _deliveries = [];
    private readonly HashSet<string> _allowed = [Permissions.UserView, Permissions.JobView, Permissions.BackupView, Permissions.AuditView];
    private readonly DashboardService _service;
    private bool _departmentOnly;

    public DashboardServiceTests()
    {
        _access.FindScopeAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => _scopes.GetValueOrDefault((call.ArgAt<string>(0), call.ArgAt<string>(1)), Nowhere));
        _notices.ListWaitingAsync(Arg.Any<CancellationToken>()).Returns((IReadOnlyList<NoticeListItemDto>?)null);
        var reference = Substitute.For<IReferenceDataService>();
        reference.GetDepartmentsAsync(Arg.Any<CancellationToken>()).Returns([new DepartmentDto(1, "CSE", "Computer Science"), new DepartmentDto(2, "BBA", "Business"), new DepartmentDto(3, "ENG", "English")]);
        _access.FindScopeAsync(Arg.Any<string>(), Roles.SystemAdministrator, Arg.Any<CancellationToken>())
            .Returns(call => new AccessScopeDto(_allowed.Contains(call.ArgAt<string>(0)) && !_departmentOnly, _departmentOnly ? [1] : [], []));
        _backups.GetStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new BackupStatusDto(true, [], _clock.Now.AddHours(-3), null, null, [], [], true));
        _noticeBoard.ListAsync(1, Arg.Any<CancellationToken>()).Returns(new PagedResult<PublishedNoticeDto>(
            [.. Enumerable.Range(1, 7).Select(i => new PublishedNoticeDto(i, $"Notice {i}", "", null, _clock.Now))], 1, 20, 7));
        _auditLog.SearchAsync(Arg.Any<AuditSearchRequest>(), Arg.Any<CancellationToken>()).Returns(new PagedResult<AuditListItemDto>(
            [Audit(2, nameof(AuditAction.Updated)), Audit(3, nameof(AuditAction.Exported))], 1, 20, 2));
        var offeringTeachers = Substitute.For<IOfferingTeacherService>();
        offeringTeachers.FindWithoutTeacherAsync(Arg.Any<CancellationToken>()).Returns((IReadOnlyList<OpenOfferingsDto>?)null);
        var financeReports = Substitute.For<IFinanceReportService>();
        financeReports.FindSummaryAsync(Arg.Any<CancellationToken>()).Returns((FinanceSummaryDto?)null);
        var examinations = Substitute.For<IExamEventService>();
        examinations.FindCurrentAsync(Arg.Any<CancellationToken>()).Returns((IReadOnlyList<ExamEventListItemDto>?)null);
        var committees = Substitute.For<IExamCommitteeService>();
        committees.FindMissingAsync(Arg.Any<CancellationToken>()).Returns((IReadOnlyList<OpenOfferingsDto>?)null);
        _service = new DashboardService(_user, _access, _accounts.AsRepository(), _deliveries.AsRepository(), _students.AsRepository(), reference,
            _backups, _auditLog, _notices, _noticeBoard, offeringTeachers, financeReports, Substitute.For<IMyFeesService>(), Substitute.For<IMyRegistrationService>(),
            Substitute.For<IRegistrationService>(), Substitute.For<IMyRoutineService>(), Substitute.For<IClassService>(), Substitute.For<IAttendanceService>(),
            Substitute.For<IExcusedAbsenceService>(), examinations, committees, Substitute.For<IExamDutyService>(), Substitute.For<IMyExamEntryService>(), Substitute.For<IInCourseMarkService>(),
            Substitute.For<IMakeUpTestService>(), _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UI34_System_administrator_sees_users_locks_failed_messages_backup_and_changes()
    {
        _accounts.AddRange(
        [
            Account(UserAccountStatus.Active),
            Account(UserAccountStatus.Active, lockedUntil: _clock.Now.AddMinutes(10)),
            Account(UserAccountStatus.Active, expiresOn: _clock.Today.AddDays(-1)),
            Account(UserAccountStatus.Deactivated),
            Account(UserAccountStatus.Active, lockedUntil: _clock.Now.AddMinutes(-1))
        ]);
        _deliveries.AddRange(
        [
            Delivery(DeliveryStatus.Failed, daysAgo: 1), Delivery(DeliveryStatus.Failed, daysAgo: 8), Delivery(DeliveryStatus.Sent, daysAgo: 1)
        ]);

        var administrator = (await _service.GetAsync(Token)).Administrator!;

        Assert.Equal(3, administrator.ActiveUsers);
        Assert.Equal(1, administrator.LockedAccounts);
        Assert.Equal(1, administrator.FailedMessages);
        Assert.Equal(_clock.Now.AddHours(-3), administrator.Backup!.LastFull);
        Assert.Equal([2, 3], administrator.LatestAudit!.Select(e => e.Id));
        await _auditLog.Received().SearchAsync(
            Arg.Is<AuditSearchRequest>(r => r.ModuleCode == "SEC" && r.PageNumber == 1 && r.ChangesOnly), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UI34_A_box_is_left_out_when_the_matrix_no_longer_allows_its_page()
    {
        _allowed.Remove(Permissions.AuditView);
        _allowed.Remove(Permissions.BackupView);

        var administrator = (await _service.GetAsync(Token)).Administrator!;

        Assert.Null(administrator.LatestAudit);
        Assert.Null(administrator.Backup);
        Assert.NotNull(administrator.ActiveUsers);
        await _auditLog.DidNotReceiveWithAnyArgs().SearchAsync(default!, Token);
        await _backups.DidNotReceiveWithAnyArgs().GetStatusAsync(Token);
    }

    [Fact]
    public async Task SR04_A_permission_that_reaches_only_a_department_opens_no_box_and_nothing_fails()
    {
        _departmentOnly = true;

        var administrator = (await _service.GetAsync(Token)).Administrator!;

        Assert.Equal((null, null, null, null, null), (administrator.ActiveUsers, administrator.LockedAccounts,
            administrator.FailedMessages, administrator.Backup, administrator.LatestAudit));
        await _auditLog.DidNotReceiveWithAnyArgs().SearchAsync(default!, Token);
    }

    [Fact]
    public async Task UI23_Other_roles_get_no_administration_part_and_nothing_is_read_for_it()
    {
        _user.HeldRoles = [new HeldRole(Roles.Registrar)];

        var dashboard = await _service.GetAsync(Token);

        Assert.Null(dashboard.Administrator);
        await _access.DidNotReceive().FindScopeAsync(Arg.Any<string>(), Roles.SystemAdministrator, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UI31_The_registrar_sees_the_students_of_every_department_by_status()
    {
        _user.HeldRoles = [new HeldRole(Roles.Registrar)];
        Allow(Roles.Registrar, University, Permissions.DashboardView, Permissions.StudentView);
        AddStudents((1, 2025, StudentStatus.Active), (1, 2026, StudentStatus.Active), (1, 2026, StudentStatus.Expelled), (2, 2026, StudentStatus.Suspended));

        var dashboard = await _service.GetAsync(Token);

        var counts = dashboard.University!;
        Assert.Equal(["Active", "Suspended", "Expelled"], counts.Statuses);
        Assert.Equal(["CSE 2,0,1", "BBA 0,1,0", "ENG 0,0,0"], counts.Rows.Select(r => $"{r.DepartmentCode} {string.Join(',', r.Counts)}"));
        Assert.Equal((2, 1, 0), (counts.Total("Active"), counts.Total("Suspended"), counts.Total("AwaitingReadmission")));
        Assert.Null(dashboard.Department);
        Assert.Null(dashboard.ToDo); // the role may not fill in the records here
    }

    [Theory]
    [InlineData(Permissions.DashboardView)]
    [InlineData(Permissions.StudentView)]
    public async Task FRSEC11_The_counts_of_the_registrar_need_both_permissions(string only)
    {
        _user.HeldRoles = [new HeldRole(Roles.Registrar)];
        Allow(Roles.Registrar, University, only);

        Assert.Null((await _service.GetAsync(Token)).University);
    }

    [Theory]
    [InlineData(Roles.DepartmentChairman, true)]
    [InlineData(Roles.DepartmentChairman, false)]
    [InlineData(Roles.DepartmentCoordinator, false)] // the matrix gives the Coordinator the list, which is all that these counts show
    public async Task UI30_A_chairman_or_coordinator_sees_the_batches_of_the_own_department_only(string role, bool hasDashboard)
    {
        _user.HeldRoles = [new HeldRole(role, 1)];
        Allow(role, new AccessScopeDto(false, [1], []), hasDashboard ? [Permissions.StudentView, Permissions.DashboardView] : [Permissions.StudentView]);
        AddStudents((1, 2025, StudentStatus.Active), (1, 2026, StudentStatus.Active), (1, 2026, StudentStatus.Active), (2, 2026, StudentStatus.Active));
        AddStudents((1, 2018, StudentStatus.Graduated));
        _students[^1].Section.Batch.ArchivedAt = _clock.Now;

        var dashboard = await _service.GetAsync(Token);

        Assert.Null(dashboard.University);
        if (role == Roles.DepartmentChairman && !hasDashboard)
            Assert.Null(dashboard.Department);
        else
            Assert.Equal([(1, 2026, 2), (1, 2025, 1)], dashboard.Department!.Rows.Select(r => (r.DepartmentId, r.Batch!.Value, r.Counts.Single())));
    }

    [Fact]
    public async Task UI26_To_do_shows_the_notices_to_decide_and_the_records_to_complete()
    {
        _user.HeldRoles = [new HeldRole(Roles.Registrar)];
        Allow(Roles.Registrar, University, Permissions.StudentView, Permissions.StudentEdit, Permissions.StudentPersonalDataView);
        AddStudents((1, 2025, StudentStatus.Active), (2, 2026, StudentStatus.Active));
        _notices.ListWaitingAsync(Arg.Any<CancellationToken>()).Returns([new NoticeListItemDto(4, "Winter vacation", null, true, "PendingApproval", "Rahim", _clock.Now, null, false)]);

        var toDo = (await _service.GetAsync(Token)).ToDo!;

        Assert.Equal((4, 2), (Assert.Single(toDo.Notices!).Id, toDo.RecordsWithGaps));
    }

    private static readonly AccessScopeDto University = new(true, [], []);
    private static readonly AccessScopeDto Nowhere = new(false, [], []);

    private void Allow(string role, AccessScopeDto scope, params string[] permissions)
    {
        foreach (var permission in permissions)
            _scopes[(permission, role)] = scope;
    }

    private void AddStudents(params (int DepartmentId, int Year, StudentStatus Status)[] students) => _students.AddRange(students.Select(s => new Student
    {
        StudentId = $"{_students.Count}", Status = s.Status, EarlierReadmissions = 0, Gender = Gender.Female, UserAccount = new UserAccount(),
        Section = new Section { Batch = new Batch { AdmissionYear = (short)s.Year, Program = new UA.Entities.Academics.Program { DepartmentId = s.DepartmentId } } }
    }));

    [Fact]
    public async Task UI26_Dashboard_shows_the_five_latest_notices() =>
        Assert.Equal([1, 2, 3, 4, 5], (await _service.GetAsync(Token)).LatestNotices.Select(n => n.Id));

    private UserAccount Account(UserAccountStatus status, DateTimeOffset? lockedUntil = null, DateOnly? expiresOn = null) => new()
    {
        Id = _accounts.Count + 1, UserName = $"user{_accounts.Count}", Status = status, LockedUntil = lockedUntil, ExpiresOn = expiresOn
    };

    private NotificationDelivery Delivery(DeliveryStatus status, int daysAgo) =>
        new() { Status = status, CreatedAt = _clock.Now.AddDays(-daysAgo) };

    private AuditListItemDto Audit(int id, string action) => new(id, _clock.Now, "Admin", null, "SEC", action, "sec.UserRole", "1", null);
}
