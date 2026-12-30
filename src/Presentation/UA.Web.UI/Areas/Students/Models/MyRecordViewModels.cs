using System.ComponentModel.DataAnnotations;

namespace UA.Web.UI.Areas.Students.Models;

/// <summary>The addresses that the student changes (FR-STU-16).</summary>
public sealed class MyAddressesViewModel
{
    [Required]
    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter your present address.")]
    [StringLength(500, ErrorMessage = "The address is too long. Use at most {1} characters.")]
    [Display(Name = "Present address")]
    public string? PresentAddress { get; set; }

    [Required(ErrorMessage = "Enter your permanent address.")]
    [StringLength(500, ErrorMessage = "The address is too long. Use at most {1} characters.")]
    [Display(Name = "Permanent address")]
    public string? PermanentAddress { get; set; }
}

public sealed class MyMobileNumberViewModel
{
    [Required(ErrorMessage = "Enter the new number, for example 01712345678.")]
    [RegularExpression(@"\+?[0-9]{8,19}", ErrorMessage = "This is not a mobile number. Use digits only, for example 01712345678.")]
    [Display(Name = "New mobile number")]
    public string MobileNumber { get; set; } = "";

    [Required(ErrorMessage = "Enter the password that you sign in with.")]
    [DataType(DataType.Password)]
    [Display(Name = "Your password")]
    public string Password { get; set; } = "";
}

public sealed class MyPhotoViewModel
{
    [Required]
    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Choose the file.")]
    [Display(Name = "File")]
    public IFormFile? File { get; set; }
}
