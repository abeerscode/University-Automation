using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace UA.Web.UI.Areas.Administration.Models;

/// <summary>A new value of a parameter, for the university or one department.</summary>
public sealed class ChangeParameterViewModel
{
    public int Id { get; set; }

    /// <summary>Null for the whole university.</summary>
    public int? DepartmentId { get; set; }

    /// <summary>The version the user saw, so that two people do not overwrite each other.</summary>
    public int LastVersionNo { get; set; }

    /// <summary>Shown only, like the next four: the Facade reads the parameter by its ID.</summary>
    public string? Name { get; set; }

    public string? ScopeName { get; set; }

    public string? PresentValue { get; set; }

    public string? Unit { get; set; }

    public string? AuthorityBody { get; set; }

    [Required(ErrorMessage = "Enter the new value.")]
    [StringLength(200, ErrorMessage = "The value is too long. Use at most {1} characters.")]
    [Display(Name = "New value")]
    public string Value { get; set; } = "";

    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the decision")]
    public string? ReferenceNo { get; set; }

    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason (optional)")]
    public string? Reason { get; set; }

    /// <summary>The value for which the page showed the warning about an unusually large change.</summary>
    public string? ConfirmedValue { get; set; }

    [BindNever]
    public string? Warning { get; set; }
}
