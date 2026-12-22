using NSubstitute;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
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
    private readonly List<UserAccount> _accounts = [];
    private readonly List<NotificationDelivery> _deliveries = [];
    private readonly HashSet<string> _allowed = [Permissions.UserView, Permissions.JobView, Permissions.BackupView, Permissions.AuditView];
    private readonly DashboardService _service;
    private bool _departmentOnly;

    public DashboardServiceTests()
    {
        _access.FindScopeAsync(Arg.Any<string>(), Roles.SystemAdministrator, Arg.Any<CancellationToken>())
            .Returns(call => new AccessScopeDto(_allowed.Contains(call.ArgAt<string>(0)) && !_departmentOnly, _departmentOnly ? [1] : [], []));
        _backups.GetStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new BackupStatusDto(true, [], _clock.Now.AddHours(-3), null, null, [], [], true));
        _noticeBoard.ListAsync(1, Arg.Any<CancellationToken>()).Returns(new PagedResult<PublishedNoticeDto>(
            [.. Enumerable.Range(1, 7).Select(i => new PublishedNoticeDto(i, $"Notice {i}", "", null, _clock.Now))], 1, 20, 7));
        _auditLog.SearchAsync(Arg.Any<AuditSearchRequest>(), Arg.Any<CancellationToken>()).Returns(new PagedResult<AuditListItemDto>(
            [Audit(2, nameof(AuditAction.Updated)), Audit(3, nameof(AuditAction.Exported))], 1, 20, 2));
        _service = new DashboardService(_user, _access, _accounts.AsRepository(), _deliveries.AsRepository(), _backups, _auditLog,
            _noticeBoard, _clock);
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
        await _auditLog.DidNotReceiveWithAnyArgs().SearchAsync(default!, default);
        await _backups.DidNotReceiveWithAnyArgs().GetStatusAsync(default);
    }

    [Fact]
    public async Task SR04_A_permission_that_reaches_only_a_department_opens_no_box_and_nothing_fails()
    {
        _departmentOnly = true;

        var administrator = (await _service.GetAsync(Token)).Administrator!;

        Assert.Equal((null, null, null, null, null), (administrator.ActiveUsers, administrator.LockedAccounts,
            administrator.FailedMessages, administrator.Backup, administrator.LatestAudit));
        await _auditLog.DidNotReceiveWithAnyArgs().SearchAsync(default!, default);
    }

    [Fact]
    public async Task UI23_Other_roles_get_no_administration_part_and_nothing_is_read_for_it()
    {
        _user.HeldRoles = [new HeldRole(Roles.Registrar)];

        var dashboard = await _service.GetAsync(Token);

        Assert.Null(dashboard.Administrator);
        await _access.DidNotReceiveWithAnyArgs().FindScopeAsync(default!, default!, default);
    }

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
