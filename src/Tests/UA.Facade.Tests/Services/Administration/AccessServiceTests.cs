using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Implementation.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class AccessServiceTests
{
    private readonly FakeUser _user = new(7);
    private readonly AuditContext _auditContext = new();
    private readonly AccessService _service;

    public AccessServiceTests()
    {
        var registrar = new Role { Code = Roles.Registrar, ScopeType = RoleScopeType.University };
        var chairman = new Role { Code = Roles.DepartmentChairman, ScopeType = RoleScopeType.Department };
        var edit = new Permission { Code = Permissions.NoticeEdit };
        var approve = new Permission { Code = Permissions.NoticeApprove };
        _service = new AccessService(new List<RolePermission>
        {
            new() { Role = registrar, Permission = edit, IsAllowed = true },
            new() { Role = chairman, Permission = edit, IsAllowed = true },
            new() { Role = chairman, Permission = approve, IsAllowed = false }
        }.AsRepository(), _user, _auditContext);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SR04_Visitor_and_unlisted_or_switched_off_permission_are_denied()
    {
        Assert.False(await _service.IsAllowedAsync([Permissions.NoticeEdit], Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RequireAsync(Permissions.NoticeEdit, Token));

        _user.HeldRoles = [new HeldRole(Roles.DepartmentChairman, 2)];
        Assert.False(await _service.IsAllowedAsync([Permissions.NoticeApprove, Permissions.UserView], Token));
        Assert.True(await _service.IsAllowedAsync([Permissions.NoticeApprove, Permissions.NoticeEdit], Token));
    }

    [Fact]
    public async Task SR04_Department_role_works_only_in_its_department()
    {
        _user.HeldRoles = [new HeldRole(Roles.DepartmentChairman, 2)];

        var scope = await _service.RequireAsync(Permissions.NoticeEdit, Token);
        Assert.False(scope.IsUniversityWide);
        Assert.Equal([2], scope.DepartmentIds);

        await _service.RequireForAsync(Permissions.NoticeEdit, 2, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RequireForAsync(Permissions.NoticeEdit, 3, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RequireForAsync(Permissions.NoticeEdit, null, Token));
    }

    [Fact]
    public async Task FRSEC05_Audit_names_the_appointment_that_allowed_the_action()
    {
        _user.HeldRoles = [new HeldRole(Roles.DepartmentChairman, 2), new HeldRole(Roles.DepartmentChairman, 3, 9)];

        await _service.RequireForAsync(Permissions.NoticeEdit, 2, Token);
        Assert.Null(_auditContext.ActingAppointmentId);

        await _service.RequireForAsync(Permissions.NoticeEdit, 3, Token);
        Assert.Equal(9, _auditContext.ActingAppointmentId);

        // A step that moves a record from department 3 to the own department still needed the appointment.
        await _service.RequireForAsync(Permissions.NoticeEdit, 2, Token);
        await _service.RequireAsync(Permissions.NoticeEdit, Token);
        Assert.Equal(9, _auditContext.ActingAppointmentId);
    }
}
