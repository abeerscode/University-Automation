using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Tests.Services.Administration;

public class PermissionMatrixServiceTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly List<RolePermission> _matrix = [new() { Id = 1, RoleId = 1, PermissionId = 1, IsAllowed = true }];
    private readonly List<UserRole> _userRoles = [];
    private readonly List<ActingAppointment> _appointments = [];
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly AuditContext _auditContext = new();
    private readonly PermissionMatrixService _service;

    public PermissionMatrixServiceTests()
    {
        _currentUser.UserId.Returns(UserId);
        _currentUser.HeldRoles.Returns([new HeldRole(Roles.SystemAdministrator)]);
        var clock = Substitute.For<IClock>();
        clock.Today.Returns(Today);
        _service = new PermissionMatrixService(
        new List<Role> { new() { Id = 1, Code = Roles.Teacher, Name = "Teacher" }, new() { Id = 2, Code = Roles.SystemAdministrator } }.AsRepository(),
        new List<Permission>
        {
            new() { Id = 1, Code = Permissions.NoticeEdit }, new() { Id = 2, Code = Permissions.JobView },
            new() { Id = 3, Code = Permissions.AuditView }, new() { Id = 4, Code = Permissions.PermissionManage }
        }.AsRepository(),
        _matrix.AsRepository(), _userRoles.AsRepository(), _appointments.AsRepository(), _unitOfWork, _access, _currentUser,
        _auditContext, clock);
    }

    private const int UserId = 7;

    private static readonly DateOnly Today = new(2026, 12, 27);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task SaveAsync(string role, params PermissionChangeDto[] changes) =>
        _service.SaveRoleAsync(new SaveRolePermissionsRequest(role, " Asked by the Registrar ", changes), Token);

    [Fact]
    public async Task FRSEC03_Save_switches_cells_on_and_off_without_deleting()
    {
        await SaveAsync(Roles.Teacher,
            new(Permissions.NoticeEdit, true, false), new(Permissions.JobView, false, true), new(Permissions.AuditView, false, false));

        Assert.Equal([(1, false), (2, true)], _matrix.Select(cell => (cell.PermissionId, cell.IsAllowed)));
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
        Assert.Equal("Asked by the Registrar", _auditContext.Summary);
    }

    [Fact]
    public async Task BR43_Nobody_alone_allows_a_new_action_to_a_role_they_hold()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => SaveAsync(Roles.SystemAdministrator, new PermissionChangeDto(Permissions.NoticeEdit, false, true)));
        Assert.Single(_matrix);
        Assert.True((await _service.GetRoleAsync(Roles.SystemAdministrator, Token)).IsOwnRole);
        Assert.False((await _service.GetRoleAsync(Roles.Teacher, Token)).IsOwnRole);
    }

    [Theory]
    [InlineData(1, null, false, true)]
    [InlineData(-9, 0, false, true)]
    [InlineData(-9, -1, false, false)]
    [InlineData(1, null, true, false)]
    public async Task BR43_A_role_that_starts_later_counts_as_held_and_an_ended_one_does_not(
        int startsIn, int? endsIn, bool isRevoked, bool isRefused)
    {
        _userRoles.Add(new UserRole
        {
            UserAccountId = UserId, Role = new Role { Code = Roles.Teacher }, StartDate = Today.AddDays(startsIn),
            EndDate = endsIn is { } days ? Today.AddDays(days) : null, RevokedAt = isRevoked ? DateTimeOffset.UnixEpoch : null
        });

        var save = SaveAsync(Roles.Teacher, new PermissionChangeDto(Permissions.JobView, false, true));

        if (isRefused)
            await Assert.ThrowsAsync<BusinessRuleException>(() => save);
        else
            await save;
    }

    [Theory]
    [InlineData(3, 9, false, true)]
    [InlineData(-9, 0, false, true)]
    [InlineData(-9, -1, false, false)]
    [InlineData(3, 9, true, false)]
    public async Task BR43_An_acting_role_counts_as_held_until_it_ends(int startsIn, int endsIn, bool isRevoked, bool isRefused)
    {
        _appointments.Add(new ActingAppointment
        {
            UserAccountId = UserId, Role = new Role { Code = Roles.Teacher }, StartDate = Today.AddDays(startsIn),
            EndDate = Today.AddDays(endsIn), RevokedAt = isRevoked ? DateTimeOffset.UnixEpoch : null
        });

        var save = SaveAsync(Roles.Teacher, new PermissionChangeDto(Permissions.JobView, false, true));

        if (isRefused)
            await Assert.ThrowsAsync<BusinessRuleException>(() => save);
        else
            await save;
    }

    [Fact]
    public async Task BR43_An_action_can_be_taken_from_a_role_that_the_user_holds()
    {
        _userRoles.Add(new UserRole { UserAccountId = UserId, Role = new Role { Code = Roles.Teacher }, StartDate = Today });

        await SaveAsync(Roles.Teacher, new PermissionChangeDto(Permissions.NoticeEdit, true, false));

        Assert.False(_matrix[0].IsAllowed);
    }

    [Fact]
    public async Task SR12_Save_refuses_a_form_that_someone_else_made_out_of_date() =>
        await Assert.ThrowsAsync<ConcurrencyException>(() => SaveAsync(Roles.Teacher, new PermissionChangeDto(Permissions.NoticeEdit, false, true)));

    [Fact]
    public async Task FRSEC03_Fixed_cells_cannot_be_changed()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => SaveAsync(Roles.Teacher, new PermissionChangeDto(Permissions.AuditView, false, true)));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => SaveAsync(Roles.SystemAdministrator, new PermissionChangeDto(Permissions.PermissionManage, true, false)));
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(Token);
    }

    [Fact]
    public async Task SR04_Only_the_permission_holder_sees_or_changes_the_matrix()
    {
        _access.RequireForAsync(Permissions.PermissionManage, null, Token).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetRolesAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetRoleAsync(Roles.Teacher, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => SaveAsync(Roles.Teacher));
    }
}
