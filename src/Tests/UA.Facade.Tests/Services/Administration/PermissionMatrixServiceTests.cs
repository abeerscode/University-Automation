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

namespace UA.Facade.Tests.Services.Administration;

public class PermissionMatrixServiceTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly List<RolePermission> _matrix = [new() { Id = 1, RoleId = 1, PermissionId = 1, IsAllowed = true }];
    private readonly PermissionMatrixService _service;

    public PermissionMatrixServiceTests() => _service = new PermissionMatrixService(
        new List<Role> { new() { Id = 1, Code = Roles.Teacher, Name = "Teacher" }, new() { Id = 2, Code = Roles.SystemAdministrator } }.AsRepository(),
        new List<Permission>
        {
            new() { Id = 1, Code = Permissions.NoticeEdit }, new() { Id = 2, Code = Permissions.JobView },
            new() { Id = 3, Code = Permissions.AuditView }, new() { Id = 4, Code = Permissions.PermissionManage }
        }.AsRepository(),
        _matrix.AsRepository(), _unitOfWork, _access);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task SaveAsync(string role, params PermissionChangeDto[] changes) =>
        _service.SaveRoleAsync(new SaveRolePermissionsRequest(role, changes), Token);

    [Fact]
    public async Task FRSEC03_Save_switches_cells_on_and_off_without_deleting()
    {
        await SaveAsync(Roles.Teacher,
            new(Permissions.NoticeEdit, true, false), new(Permissions.JobView, false, true), new(Permissions.AuditView, false, false));

        Assert.Equal([(1, false), (2, true)], _matrix.Select(cell => (cell.PermissionId, cell.IsAllowed)));
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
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
