using System.ComponentModel.DataAnnotations;

namespace UA.Web.UI.Areas.Administration.Models;

public sealed class NewAuthorityViewModel
{
    [Required(ErrorMessage = "Choose the kind of appointment.")]
    [Display(Name = "Kind of appointment")]
    public string Kind { get; set; } = "";

    [Required(ErrorMessage = "Choose the role.")]
    [Display(Name = "Role")]
    public string RoleCode { get; set; } = "";

    [Required(ErrorMessage = "Choose the body or office.")]
    [Display(Name = "Who may order it")]
    public string BodyCode { get; set; } = "";

    [Required(ErrorMessage = "Enter the reference number of the Syndicate's decision.")]
    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the Syndicate's decision")]
    public string ReferenceNo { get; set; } = "";

    [Required(ErrorMessage = "Enter the reason. It is kept with the change.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";
}

public sealed class EndAuthorityViewModel
{
    public int Id { get; set; }

    /// <summary>Shown only, like the body: the Facade reads the entry again.</summary>
    public string? Appointment { get; set; }

    public string? BodyName { get; set; }

    [Required(ErrorMessage = "Enter the reference number of the Syndicate's decision.")]
    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the Syndicate's decision")]
    public string ReferenceNo { get; set; } = "";

    [Required(ErrorMessage = "Enter the reason. It is kept with the change.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";
}

public sealed class DecideAuthorityViewModel
{
    public int Id { get; set; }

    public int ChangeId { get; set; }

    /// <summary>What happens when the change is confirmed. Shown only, like the texts below: the Facade reads the change again.</summary>
    public string? Effect { get; set; }

    public string? RequestedBy { get; set; }

    public string? RequestReason { get; set; }

    public int ApprovalRecordId { get; set; }

    public string? ReferenceNo { get; set; }

    public string? DecisionSubject { get; set; }

    [StringLength(500, ErrorMessage = "The note is too long. Use at most {1} characters.")]
    [Display(Name = "Note (required to reject)")]
    public string? Note { get; set; }

    /// <summary>The button pressed.</summary>
    public bool Confirm { get; set; }
}

public sealed class WithdrawAuthorityViewModel
{
    public int Id { get; set; }

    public int ChangeId { get; set; }

    /// <summary>Shown only.</summary>
    public string? Effect { get; set; }

    [Required(ErrorMessage = "Enter the reason. It is kept with the change.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";
}
