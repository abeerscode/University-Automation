namespace UA.Web.UI.Areas.Administration.Models;

public sealed class EditPermissionsViewModel
{
    public string RoleCode { get; set; } = "";

    /// <summary>Shown only; the role is found by its code.</summary>
    public string? RoleName { get; set; }

    public IList<PermissionRowViewModel> Permissions { get; set; } = [];
}

public sealed class PermissionRowViewModel
{
    public string Code { get; set; } = "";

    public string? Name { get; set; }

    public bool IsExport { get; set; }

    public bool IsFixed { get; set; }

    public bool WasAllowed { get; set; }

    public bool IsAllowed { get; set; }
}
