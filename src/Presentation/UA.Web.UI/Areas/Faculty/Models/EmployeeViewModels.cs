using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using UA.Facade.DTO.Faculty;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Faculty.Models;

/// <summary>The choices of the forms and filters, with the words people use.</summary>
public static class EmployeeChoices
{
    public static IReadOnlyList<SelectListItem> Designations =>
    [
        new("Lecturer", "Lecturer"), new("Assistant professor", "AssistantProfessor"), new("Associate professor", "AssociateProfessor"),
        new("Professor", "Professor")
    ];

    public static IReadOnlyList<SelectListItem> FacultyTypes => [new("Full-time", "FullTime"), new("Part-time", "PartTime"), new("Guest", "Guest")];

    public static IReadOnlyList<SelectListItem> Statuses => [new("Active", "Active"), new("On leave", "OnLeave"), new("Left", "Left")];

    /// <summary>The words for a stored value.</summary>
    public static string TextOf(IReadOnlyList<SelectListItem> choices, string? value) => choices.FirstOrDefault(c => c.Value == value)?.Text ?? "";
}

/// <summary>The filter line and one page of people.</summary>
public sealed class EmployeeListViewModel
{
    [StringLength(100)]
    [Display(Name = "Name or employee reference")]
    public string? Text { get; set; }

    [Display(Name = "Post")]
    public string? Post { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Faculty type")]
    public string? FacultyType { get; set; }

    [Display(Name = "Status")]
    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    public string? Sort { get; set; }

    public string? Dir { get; set; }

    public PagedResult<EmployeeListItemDto>? Result { get; set; }
}

/// <summary>The search for the account of a new profile.</summary>
public sealed class FindAccountViewModel
{
    /// <summary>True for a staff member, false for a teacher.</summary>
    public bool ForStaff { get; set; }

    [StringLength(100)]
    [Display(Name = "Name or user name")]
    public string? Text { get; set; }

    public IReadOnlyList<AccountChoiceDto> Accounts { get; set; } = [];
}

/// <summary>What every profile has.</summary>
public abstract class IdentityViewModel : IValidatableObject
{
    /// <summary>A teacher needs a name in Bangla; the form then marks the field. The Facade checks it again.</summary>
    public abstract bool NeedsBanglaName { get; }

    [Required(ErrorMessage = "Enter the employee reference.")]
    [StringLength(30, ErrorMessage = "The employee reference is too long. Use at most {1} characters.")]
    [Display(Name = "Employee reference")]
    public string EmployeeReference { get; set; } = "";

    [Required(ErrorMessage = "Enter the name in English.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Name in English")]
    public string NameEnglish { get; set; } = "";

    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Name in Bangla")]
    public string? NameBangla { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (NeedsBanglaName && string.IsNullOrWhiteSpace(NameBangla))
            yield return new ValidationResult("A teacher needs a name in Bangla. Enter it.", [nameof(NameBangla)]);
    }
}

public sealed class CreateTeacherViewModel : IdentityViewModel
{
    public override bool NeedsBanglaName => true;

    public int AccountId { get; set; }

    /// <summary>Shown only; the account is found by its ID.</summary>
    public string? UserName { get; set; }

    public TeacherFieldsViewModel Post { get; set; } = new();
}

public sealed class CreateStaffViewModel : IdentityViewModel
{
    public override bool NeedsBanglaName => false;

    public int AccountId { get; set; }

    /// <summary>Shown only; the account is found by its ID.</summary>
    public string? UserName { get; set; }

    public StaffFieldsViewModel Post { get; set; } = new();
}

public sealed class EditEmployeeViewModel : IdentityViewModel
{
    public override bool NeedsBanglaName => IsTeacher;

    /// <summary>Only for the form: whether the person teaches now.</summary>
    public bool IsTeacher { get; set; }

    public int Id { get; set; }

    public string RowVersion { get; set; } = "";
}

/// <summary>The post as a teacher.</summary>
public sealed class TeacherFieldsViewModel
{
    [Required(ErrorMessage = "Choose the department.")]
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Required(ErrorMessage = "Choose the designation.")]
    [Display(Name = "Designation")]
    public string Designation { get; set; } = "";

    [Required(ErrorMessage = "Choose the faculty type.")]
    [Display(Name = "Faculty type")]
    public string FacultyType { get; set; } = "";

    [StringLength(500, ErrorMessage = "The specialisation is too long. Use at most {1} characters.")]
    [Display(Name = "Specialisation")]
    public string? Specialisation { get; set; }

    internal TeacherPostRequest ToRequest(bool isActive = true) => new(DepartmentId!.Value, Designation, FacultyType, Specialisation, isActive);
}

/// <summary>The post in an office or department. The choice "d1" is department 1, "o1" is office 1.</summary>
public sealed class StaffFieldsViewModel
{
    [Required(ErrorMessage = "Enter the designation, for example Section Officer.")]
    [StringLength(100, ErrorMessage = "The designation is too long. Use at most {1} characters.")]
    [Display(Name = "Designation")]
    public string Designation { get; set; } = "";

    [Required(ErrorMessage = "Choose the office or department.")]
    [RegularExpression("[do][0-9]{1,9}", ErrorMessage = "Choose the office or department from the list.")]
    [Display(Name = "Office or department")]
    public string Place { get; set; } = "";

    internal static string PlaceOf(int? departmentId, int? officeId) => departmentId is { } id ? $"d{id}" : $"o{officeId}";

    internal StaffPostRequest ToRequest(bool isActive = true)
    {
        var id = int.Parse(Place.AsSpan(1), System.Globalization.CultureInfo.InvariantCulture);
        return new StaffPostRequest(Designation, Place[0] == 'd' ? id : null, Place[0] == 'o' ? id : null, isActive);
    }
}

public sealed class TeacherPostViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    public string? PersonName { get; set; }

    /// <summary>True when the person has no such post yet.</summary>
    public bool IsNew { get; set; }

    public TeacherFieldsViewModel Post { get; set; } = new();

    [Display(Name = "The person teaches")]
    public bool IsActive { get; set; } = true;
}

public sealed class StaffPostViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    public string? PersonName { get; set; }

    /// <summary>True when the person has no such post yet.</summary>
    public bool IsNew { get; set; }

    public StaffFieldsViewModel Post { get; set; } = new();

    [Display(Name = "The person holds this post")]
    public bool IsActive { get; set; } = true;
}

public sealed class QualificationViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    public string? PersonName { get; set; }

    /// <summary>Null for a new line.</summary>
    public int? QualificationId { get; set; }

    [Required(ErrorMessage = "Enter the degree, for example PhD.")]
    [StringLength(100, ErrorMessage = "The degree is too long. Use at most {1} characters.")]
    [Display(Name = "Degree")]
    public string Degree { get; set; } = "";

    [StringLength(200, ErrorMessage = "The subject is too long. Use at most {1} characters.")]
    [Display(Name = "Subject")]
    public string? Subject { get; set; }

    [Required(ErrorMessage = "Enter the university or institute.")]
    [StringLength(200, ErrorMessage = "The institution is too long. Use at most {1} characters.")]
    [Display(Name = "Institution")]
    public string Institution { get; set; } = "";

    [Range(1950, 2100, ErrorMessage = "Enter a year from {1}, for example 2019.")]
    [Display(Name = "Year")]
    public int? AwardedYear { get; set; }

    [Display(Name = "Show this qualification")]
    public bool IsActive { get; set; } = true;
}

public sealed class ChangeStatusViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    public string? PersonName { get; set; }

    [Required(ErrorMessage = "Choose the new status.")]
    [Display(Name = "New status")]
    public string Status { get; set; } = "";

    [Required(ErrorMessage = "Enter the day the status starts.")]
    [DataType(DataType.Date)]
    [Display(Name = "From")]
    public DateOnly? EffectiveDate { get; set; }

    [Required(ErrorMessage = "Enter why the status changes.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the order")]
    public string? OrderReferenceNo { get; set; }
}

public sealed class CorrectStatusViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    public string? PersonName { get; set; }

    [Required(ErrorMessage = "Choose the entry with the wrong date.")]
    [Display(Name = "Entry with the wrong date")]
    public int? EntryId { get; set; }

    [Required(ErrorMessage = "Enter the right date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Right date")]
    public DateOnly? EffectiveDate { get; set; }

    [Required(ErrorMessage = "Enter what was wrong.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "What was wrong")]
    public string Reason { get; set; } = "";
}

public sealed class PhotoViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    public string? PersonName { get; set; }

    [Required(ErrorMessage = "Choose a photo.")]
    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }
}

public sealed class EditOfficeViewModel
{
    /// <summary>Null for a new office.</summary>
    public int? Id { get; set; }

    public string? RowVersion { get; set; }

    [Required(ErrorMessage = "Enter a short code, for example REG.")]
    [StringLength(10, ErrorMessage = "The code is too long. Use at most {1} characters.")]
    [Display(Name = "Code")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Enter the name of the office.")]
    [StringLength(100, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Display(Name = "The office is in use")]
    public bool IsActive { get; set; } = true;
}
