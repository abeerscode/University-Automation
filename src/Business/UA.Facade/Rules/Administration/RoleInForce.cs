using System.Linq.Expressions;
using UA.Entities.Administration;

namespace UA.Facade.Rules.Administration;

/// <summary>When a role given to a person counts: from its start to its last day, unless it was revoked (FR-SEC-03).</summary>
public static class RoleInForce
{
    public static Expression<Func<UserRole, bool>> On(DateOnly date) =>
        role => role.RevokedAt == null && role.StartDate <= date && (role.EndDate == null || role.EndDate >= date);
}
