using System.ComponentModel.DataAnnotations;

namespace UA.Web.UI.Models.Account;

public sealed class CodeViewModel
{
    [Required(ErrorMessage = "Enter the code from the message.")]
    [RegularExpression(@"\s*([0-9]\s*){6}", ErrorMessage = "The code has 6 digits. Type it as it stands in the message.")]
    [StringLength(20)]
    [Display(Name = "Code")]
    public string Code { get; set; } = "";

    /// <summary>The page the visitor wanted. Followed only when it is inside this site.</summary>
    public string? ReturnUrl { get; set; }
}
