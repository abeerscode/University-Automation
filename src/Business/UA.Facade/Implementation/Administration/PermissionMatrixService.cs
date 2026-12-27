using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class PermissionMatrixService(
    IRepository<Role> roles, IRepository<Permission> permissions, IRepository<RolePermission> matrix,
    IRepository<UserRole> userRoles, IRepository<ActingAppointment> appointments, IUnitOfWork unitOfWork, IAccessService access,
    ICurrentUser currentUser, AuditContext auditContext, IClock clock) : IPermissionMatrixService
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
        return new RolePermissionsDto(role.Code, role.Name, (await OwnRolesAsync(cancellationToken)).Contains(role.Code),
            [.. all.Select(p => new PermissionCellDto(p.Code, p.Name, p.IsExport, allowed.Contains(p.Id), IsFixed(role.Code, p.Code)))]);
    }

    public async Task SaveRoleAsync(SaveRolePermissionsRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.PermissionManage, departmentId: null, cancellationToken);
        var role = await FindRoleAsync(request.RoleCode, cancellationToken);
        var permissionIds = await permissions.Query().AsNoTracking().ToDictionaryAsync(p => p.Code, p => p.Id, cancellationToken);
        var cells = await matrix.Query().Where(cell => cell.RoleId == role.Id)
            .ToDictionaryAsync(cell => cell.PermissionId, cancellationToken);

        var changes = request.Permissions.Where(change => change.IsAllowed != change.WasAllowed).ToList();
        if (changes.Any(change => change.IsAllowed)
            && SeparationOfDuties.FindOwnPermissionProblem(await OwnRolesAsync(cancellationToken), role.Code) is { } ownAccess)
            throw new BusinessRuleException(SeparationOfDuties.RuleId, ownAccess);

        foreach (var change in changes)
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

        auditContext.Summary = request.Reason.Trim();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The roles the user holds today or will hold from a later day, the acting ones included.</summary>
    private async Task<List<string>> OwnRolesAsync(CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var given = await userRoles.Query()
            .Where(r => r.UserAccountId == currentUser.UserId && r.RevokedAt == null && (r.EndDate == null || r.EndDate >= today))
            .Select(r => r.Role.Code).ToListAsync(cancellationToken);
        var acting = await appointments.Query()
            .Where(a => a.UserAccountId == currentUser.UserId && a.RevokedAt == null && a.EndDate >= today)
            .Select(a => a.Role.Code).ToListAsync(cancellationToken);
        return [.. currentUser.HeldRoles.Select(held => held.Role), .. given, .. acting];
    }

    private static bool IsFixed(string role, string permission) =>
        !PermissionMatrix.MayHold(role, permission) || PermissionMatrix.MustHold(role, permission);

    private async Task<Role> FindRoleAsync(string code, CancellationToken cancellationToken) =>
        await roles.Query().AsNoTracking().SingleOrDefaultAsync(r => r.Code == code, cancellationToken)
        ?? throw new NotFoundException($"The role {code} does not exist. Choose one from the list.");
}
