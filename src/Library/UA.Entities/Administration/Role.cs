using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The user classes of Section 3 with their scope. (FR-SEC-02, FR-SEC-03, FR-SEC-05)</summary>
public class Role : AuditableEntity
{
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public RoleScopeType ScopeType { get; set; }

    public RoleGrant GrantedThrough { get; set; }

    public bool CanBeActing { get; set; }

    public bool RequiresMfa { get; set; }

    public bool NeedsAuthorization { get; set; }

    public ICollection<RolePermission> Permissions { get; } = [];
}
