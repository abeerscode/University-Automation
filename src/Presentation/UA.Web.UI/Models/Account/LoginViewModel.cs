using System.ComponentModel.DataAnnotations;

namespace UA.Web.UI.Models.Account;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Enter your user name.")]
    [StringLength(256)]
    [Display(Name = "User name")]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "Enter your password.")]
    [StringLength(128, ErrorMessage = "The password is too long. Use at most {1} characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    /// <summary>The page the visitor wanted. Followed only when it is inside this site.</summary>
    public string? ReturnUrl { get; set; }
}
