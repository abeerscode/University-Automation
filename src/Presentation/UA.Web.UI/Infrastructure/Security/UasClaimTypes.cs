namespace UA.Web.UI.Infrastructure.Security;

/// <summary>Claims beyond the standard name identifier, name and role. Sign-in (FR-SEC-01) issues them.</summary>
public static class UasClaimTypes
{
    /// <summary>One claim per role and department, valued "&lt;role&gt;:&lt;department ID&gt;".</summary>
    public const string RoleDepartment = "uas:role-department";

    /// <summary>The role held through an acting appointment (FR-SEC-05). The role claim is issued as well.</summary>
    public const string ActingRole = "uas:acting-role";
}
