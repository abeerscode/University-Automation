using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Administration;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Administration;

internal sealed class PermissionMatrixService(
    IRepository<Role> roles, IRepository<Permission> permissions, IRepository<RolePermission> matrix,
    IUnitOfWork unitOfWork, IAccessService access) : IPermissionMatrixService
{
    public async Task<IReadOnlyList<RoleSummaryDto>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.PermissionManage, departmentId: null, cancellationToken);
        return await roles.Query().AsNoTracking().OrderBy(r => r.Name)
            .Select(r => new RoleSummaryDto(r.Code, r.Name, r.Permissions.Count(p => p.IsAllowed)))
            .ToListAsync(cancellationToken);
    }

    public async Task<RolePermissionsDto> GetRoleAsync(string roleCode, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.PermissionManage, departmentId: null, cancellationToken);
        var role = await FindRoleAsync(roleCode, cancellationToken);
        var allowed = await matrix.Query().Where(cell => cell.RoleId == role.Id && cell.IsAllowed)
            .Select(cell => cell.PermissionId).ToListAsync(cancellationToken);
        var all = await permissions.Query().AsNoTracking().OrderBy(p => p.Code).ToListAsync(cancellationToken);
        return new RolePermissionsDto(role.Code, role.Name,
            [.. all.Select(p => new PermissionCellDto(p.Code, p.Name, p.IsExport, allowed.Contains(p.Id), IsFixed(role.Code, p.Code)))]);
    }

    public async Task SaveRoleAsync(SaveRolePermissionsRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.PermissionManage, departmentId: null, cancellationToken);
        var role = await FindRoleAsync(request.RoleCode, cancellationToken);
        var permissionIds = await permissions.Query().AsNoTracking().ToDictionaryAsync(p => p.Code, p => p.Id, cancellationToken);
        var cells = await matrix.Query().Where(cell => cell.RoleId == role.Id)
            .ToDictionaryAsync(cell => cell.PermissionId, cancellationToken);

        foreach (var change in request.Permissions.Where(change => change.IsAllowed != change.WasAllowed))
        {
            if (!permissionIds.TryGetValue(change.Code, out var permissionId))
                throw new NotFoundException($"The permission {change.Code} does not exist. Open the page again.");
            if (IsFixed(role.Code, change.Code))
                throw new BusinessRuleException("FR-SEC-03",
                    $"The permission {change.Code} of the role {role.Name} is fixed by the specification. Leave it as it is.");

            var cell = cells.GetValueOrDefault(permissionId);
            if ((cell?.IsAllowed ?? false) != change.WasAllowed)
                throw new ConcurrencyException();

            if (cell is null)
                await matrix.AddAsync(new RolePermission { RoleId = role.Id, PermissionId = permissionId, IsAllowed = true }, cancellationToken);
            else
                cell.IsAllowed = change.IsAllowed;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static bool IsFixed(string role, string permission) =>
        !PermissionMatrix.MayHold(role, permission) || PermissionMatrix.MustHold(role, permission);

    private async Task<Role> FindRoleAsync(string code, CancellationToken cancellationToken) =>
        await roles.Query().AsNoTracking().SingleOrDefaultAsync(r => r.Code == code, cancellationToken)
        ?? throw new NotFoundException($"The role {code} does not exist. Choose one from the list.");
}
