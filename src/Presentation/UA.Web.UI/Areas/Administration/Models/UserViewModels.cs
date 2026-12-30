using System.ComponentModel.DataAnnotations;
using UA.Facade.DTO.Administration;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Administration.Models;

/// <summary>The filters in the query string and the page they give.</summary>
public sealed class UserListViewModel
{
    [StringLength(100)]
    [Display(Name = "Name, user name, email or mobile")]
    public string? Text { get; set; }

    [Display(Name = "Role")]
    public string? Role { get; set; }

    [Display(Name = "Status")]
    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    public string? Sort { get; set; }

    public string? Dir { get; set; }

    public PagedResult<UserListItemDto>? Result { get; set; }
}

/// <summary>The name and contact data of an account.</summary>
public abstract class UserFieldsViewModel
{
    [Required(ErrorMessage = "Enter the name of the person.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Full name")]
    public string DisplayName { get; set; } = "";

    [EmailAddress(ErrorMessage = "This is not an email address. Write it like name@example.com.")]
    [StringLength(256, ErrorMessage = "The email address is too long. Use at most {1} characters.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [RegularExpression(@"\+?[0-9]{8,19}", ErrorMessage = "This is not a mobile number. Use digits only, for example 01712345678.")]
    [Display(Name = "Mobile number")]
    public string? MobileNumber { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Last day of the account")]
    public DateOnly? ExpiresOn { get; set; }
}

public sealed class CreateUserViewModel : UserFieldsViewModel, IValidatableObject
{
    [Required(ErrorMessage = "Enter a user name.")]
    [StringLength(256, ErrorMessage = "The user name is too long. Use at most {1} characters.")]
    [RegularExpression(@"\S+", ErrorMessage = "A user name has no spaces. Remove them.")]
    [Display(Name = "User name")]
    public string UserName { get; set; } = "";

    public RoleFieldsViewModel Role { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => Role.FindProblems(isRequired: false);
}

public sealed class EditUserViewModel : UserFieldsViewModel
{
    public int Id { get; set; }

    [Required]
    public string Version { get; set; } = "";

    /// <summary>Shown only: another email address of a student needs a paper approval (FR-STU-16).</summary>
    public bool IsStudent { get; set; }

    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the approval")]
    public string? ApprovalReferenceNo { get; set; }

    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason of the change")]
    public string? ApprovalReason { get; set; }
}

public sealed class RoleFieldsViewModel
{
    [Display(Name = "Role")]
    public string? RoleCode { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "First day")]
    public DateOnly? StartDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Last day")]
    public DateOnly? EndDate { get; set; }

    public NewRole? ToRequest() => string.IsNullOrEmpty(RoleCode) ? null : new NewRole(RoleCode, DepartmentId, StartDate!.Value, EndDate);

    internal IEnumerable<ValidationResult> FindProblems(bool isRequired)
    {
        if (isRequired && string.IsNullOrEmpty(RoleCode))
            yield return new ValidationResult("Choose a role.", [$"Role.{nameof(RoleCode)}"]);
        if (!string.IsNullOrEmpty(RoleCode) && StartDate is null)
            yield return new ValidationResult("Enter the first day of the role.", [$"Role.{nameof(StartDate)}"]);
    }
}

public sealed class AddRoleViewModel : IValidatableObject
{
    public int Id { get; set; }

    /// <summary>Shown only; the account is found by its ID.</summary>
    public string? PersonName { get; set; }

    public RoleFieldsViewModel Role { get; set; } = new();

    /// <summary>Q-10: the order behind a role that needs one.</summary>
    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the order")]
    public string? OrderReferenceNo { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => Role.FindProblems(isRequired: true);
}

/// <summary>A step that needs a reason: deactivate, reactivate or revoke.</summary>
public sealed class ReasonViewModel
{
    public int Id { get; set; }

    /// <summary>The role to revoke.</summary>
    public int? RoleId { get; set; }

    /// <summary>Shown only; the records are found by their IDs.</summary>
    public string? PersonName { get; set; }

    /// <summary>Shown only.</summary>
    public string? RoleName { get; set; }

    [Required(ErrorMessage = "Enter the reason. It is kept in the audit log.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";
}
