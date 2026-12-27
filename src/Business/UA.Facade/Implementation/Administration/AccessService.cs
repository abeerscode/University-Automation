using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Administration;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Administration;

internal sealed class AccessService(
    IRepository<RolePermission> matrix, ICurrentUser currentUser, AuditContext auditContext) : IAccessService
{
    /// <summary>Read once per request, so a change of the matrix takes effect with the next request.</summary>
    private List<MatrixGrant>? _grants;

    public async Task<bool> IsAllowedAsync(IReadOnlyCollection<string> permissions, CancellationToken cancellationToken = default)
    {
        foreach (var permission in permissions)
        {
            if ((await FindAccessAsync(permission, cancellationToken)).Count > 0)
                return true;
        }

        return false;
    }

    public async Task<AccessScopeDto> RequireAsync(string permission, CancellationToken cancellationToken = default)
    {
        var access = await FindAccessAsync(permission, cancellationToken);
        Use(access, permission);
        return ToScope(access);
    }

    public async Task RequireForAsync(string permission, int? departmentId, CancellationToken cancellationToken = default)
    {
        var access = await FindAccessAsync(permission, cancellationToken);
        Use([.. access.Where(a => Reaches(a, departmentId))], permission);
    }

    public async Task RequireAnyForAsync(
        IReadOnlyCollection<string> permissions, int departmentId, CancellationToken cancellationToken = default)
    {
        var access = new List<RoleAccess>();
        foreach (var permission in permissions)
            access.AddRange((await FindAccessAsync(permission, cancellationToken)).Where(a => Reaches(a, departmentId)));
        Use(access, string.Join(" or ", permissions));
    }

    public async Task<bool> MayAsync(string permission, int departmentId, CancellationToken cancellationToken = default) =>
        (await FindAccessAsync(permission, cancellationToken)).Any(a => Reaches(a, departmentId));

    public async Task RequireRoleForAsync(
        string permission, string role, int? departmentId, CancellationToken cancellationToken = default)
    {
        var access = await FindAccessAsync(permission, cancellationToken);
        Use([.. access.Where(a => a.Held.Role == role && Reaches(a, departmentId))], permission);
    }

    public async Task<AccessScopeDto> FindScopeAsync(string permission, CancellationToken cancellationToken = default) =>
        ToScope(await FindAccessAsync(permission, cancellationToken));

    public async Task<AccessScopeDto> FindScopeAsync(string permission, string role, CancellationToken cancellationToken = default) =>
        ToScope([.. (await FindAccessAsync(permission, cancellationToken)).Where(a => a.Held.Role == role)]);

    private static bool Reaches(RoleAccess access, int? departmentId) =>
        departmentId is { } id ? access.Covers(id) : access.CoversUniversity;

    private static AccessScopeDto ToScope(IReadOnlyList<RoleAccess> access) => new(
        access.Any(a => a.CoversUniversity),
        [.. access.Where(a => a.Held.DepartmentId is { } id && a.Covers(id)).Select(a => a.Held.DepartmentId!.Value).Distinct()],
        [.. access.Select(a => a.Held.Role).Distinct()]);

    private void Use(IReadOnlyList<RoleAccess> access, string permission)
    {
        if (access.Count == 0)
            throw new AccessDeniedException($"No role of user {currentUser.UserId} allows {permission} here.");

        // An action may need several checks. When one of them passes only through an appointment, so does the action.
        auditContext.ActingAppointmentId = AccessRule.ActingAppointmentUsed(access) ?? auditContext.ActingAppointmentId;
    }

    private async Task<IReadOnlyList<RoleAccess>> FindAccessAsync(string permission, CancellationToken cancellationToken)
    {
        var heldRoles = currentUser.HeldRoles;
        if (heldRoles.Count == 0)
            return [];

        var roles = heldRoles.Select(held => held.Role).Distinct().ToList();
        _grants ??= await matrix.Query().AsNoTracking()
            .Where(cell => cell.IsAllowed && roles.Contains(cell.Role.Code))
            .Select(cell => new MatrixGrant(cell.Role.Code, cell.Role.ScopeType, cell.Permission.Code))
            .ToListAsync(cancellationToken);
        return AccessRule.FindAccess(heldRoles, _grants, permission);
    }
}
