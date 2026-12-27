using System.ComponentModel.DataAnnotations;

namespace UA.Web.UI.Areas.Administration.Models;

public sealed class EditPermissionsViewModel
{
    public string RoleCode { get; set; } = "";

    /// <summary>Shown only; the role is found by its code.</summary>
    public string? RoleName { get; set; }

    /// <summary>Shown only; the server checks it again (Q-15).</summary>
    public bool IsOwnRole { get; set; }

    [Required(ErrorMessage = "Enter the reason. It is kept in the audit log.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    public string Reason { get; set; } = "";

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
