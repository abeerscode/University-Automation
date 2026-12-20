using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace UA.Web.UI.Areas.Administration.Models;

/// <summary>The text of one message in one channel.</summary>
public sealed class EditTemplateViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    /// <summary>Shown only, like the next two: the Facade reads the template by its ID.</summary>
    [BindNever]
    public string? EventName { get; set; }

    [BindNever]
    public string? Channel { get; set; }

    [BindNever]
    public IReadOnlyList<string> Placeholders { get; set; } = [];

    [StringLength(200, ErrorMessage = "The title is too long. Use at most {1} characters.")]
    [Display(Name = "Title")]
    public string? Subject { get; set; }

    [Required(ErrorMessage = "Enter the text.")]
    [StringLength(4000, ErrorMessage = "The text is too long. Use at most {1} characters.")]
    [Display(Name = "Text")]
    public string Body { get; set; } = "";

    [Display(Name = "Use this channel for the message")]
    public bool IsEnabled { get; set; }
}
