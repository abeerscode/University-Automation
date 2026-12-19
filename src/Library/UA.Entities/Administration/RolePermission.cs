using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The configurable matrix of role against permission. (FR-SEC-03, FR-SEC-12)</summary>
public class RolePermission : AuditableEntity
{
    public int RoleId { get; set; }

    public Role Role { get; set; } = null!;

    public int PermissionId { get; set; }

    public Permission Permission { get; set; } = null!;

    public bool IsAllowed { get; set; }
}
