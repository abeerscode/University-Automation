using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.Facade.Rules.Administration;

/// <summary>When the System Administrator may give a role to a person (FR-SEC-03, FR-SEC-04).</summary>
public static class RoleAssignment
{
    /// <summary>Returns the reason to refuse, or null.</summary>
    /// <param name="role">The role to give.</param>
    /// <param name="departmentId">The department it is for.</param>
    /// <param name="start">The first day.</param>
    /// <param name="end">The last day; null for an open end.</param>
    /// <param name="today">A role cannot start in the past: nobody held it then.</param>
    /// <param name="existing">The roles the person has or had.</param>
    public static string? FindProblem(
        Role role, int? departmentId, DateOnly start, DateOnly? end, DateOnly today, IEnumerable<UserRole> existing)
    {
        if (role.GrantedThrough != RoleGrant.Administrator)
            return $"The role {role.Name} is not given by hand: it comes with the account or with an assignment. Choose another role.";
        if (role.ScopeType == RoleScopeType.Department && departmentId is null)
            return $"The role {role.Name} belongs to one department. Choose the department.";
        if (role.ScopeType != RoleScopeType.Department && departmentId is not null)
            return $"The role {role.Name} is not for one department. Leave the department empty.";
        if (start < today)
            return "The start date has passed. Choose today or a later date.";
        if (end < start)
            return "The last day is before the start date. Correct one of them.";
        if (existing.Any(held => held.RoleId == role.Id && held.DepartmentId == departmentId && held.RevokedAt is null
                && (end is null || held.StartDate <= end) && (held.EndDate is null || held.EndDate >= start)))
            return $"This person already has the role {role.Name} in these dates. Revoke it first, or choose other dates.";
        return null;
    }
}
