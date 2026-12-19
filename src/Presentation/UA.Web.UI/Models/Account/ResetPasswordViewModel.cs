using System.ComponentModel.DataAnnotations;

namespace UA.Web.UI.Models.Account;

public sealed class ResetPasswordViewModel
{
    [Required(ErrorMessage = "The link is not complete. Open it again from the message, or ask for a new one.")]
    [StringLength(128)]
    public string Token { get; set; } = "";

    [Required(ErrorMessage = "Enter a new password.")]
    [StringLength(128, ErrorMessage = "The password is too long. Use at most {1} characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Enter the new password again.")]
    [Compare(nameof(NewPassword), ErrorMessage = "The two passwords are different. Type the same password twice.")]
    [DataType(DataType.Password)]
    [Display(Name = "New password again")]
    public string ConfirmPassword { get; set; } = "";
}
