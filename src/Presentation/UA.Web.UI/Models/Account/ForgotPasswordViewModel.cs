using System.ComponentModel.DataAnnotations;

namespace UA.Web.UI.Models.Account;

public sealed class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Enter your user name.")]
    [StringLength(256)]
    [Display(Name = "User name")]
    public string UserName { get; set; } = "";
}
