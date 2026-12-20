using UA.Entities.Administration.Enums;
using UA.Framework.Security;

namespace UA.Facade.Rules.Administration;

/// <summary>
/// SR-04, FR-SEC-03: what a user may do follows from the roles in force and the permission matrix. No matching row means
/// denied.
/// </summary>
public static class AccessRule
{
    /// <summary>The roles of the user that allow the action, with how far each reaches.</summary>
    /// <param name="heldRoles">The roles in force today.</param>
    /// <param name="grants">The rows of the matrix that allow this permission to one of these roles.</param>
    /// <param name="permission">A constant of <see cref="Permissions"/>.</param>
    public static IReadOnlyList<RoleAccess> FindAccess(
        IEnumerable<HeldRole> heldRoles, IEnumerable<MatrixGrant> grants, string permission) =>
        [.. from held in heldRoles
            join grant in grants on held.Role equals grant.Role
            where grant.Permission == permission && PermissionMatrix.MayHold(held.Role, permission)
            select new RoleAccess(held, grant.Scope)];

    /// <summary>
    /// The appointment to name in the audit log: only when no role of the user's own allowed the action (FR-SEC-05).
    /// </summary>
    public static int? ActingAppointmentUsed(IReadOnlyCollection<RoleAccess> used) =>
        used.Any(access => access.Held.ActingAppointmentId is null) ? null : used.FirstOrDefault()?.Held.ActingAppointmentId;
}

/// <summary>One allowed cell of the permission matrix.</summary>
public sealed record MatrixGrant(string Role, RoleScopeType Scope, string Permission);

/// <summary>A role that allows an action.</summary>
public sealed record RoleAccess(HeldRole Held, RoleScopeType Scope)
{
    /// <summary>
    /// A department role reaches its own department. A role for own data or assigned work reaches no department as a
    /// whole: the service checks the assignment or the owner.
    /// </summary>
    public bool Covers(int departmentId) => CoversUniversity
        || (Scope == RoleScopeType.Department && Held.DepartmentId == departmentId);

    public bool CoversUniversity => Scope is RoleScopeType.University or RoleScopeType.Admission or RoleScopeType.Technical;
}
