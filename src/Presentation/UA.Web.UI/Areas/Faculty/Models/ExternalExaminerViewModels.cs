using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Faculty;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Faculty.Models;

public sealed class ExternalExaminerListViewModel
{
    [StringLength(100)]
    [Display(Name = "Name, university or department")]
    public string? Text { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public PagedResult<ExternalExaminerDto>? Result { get; set; }
}

public sealed class ExternalAccountViewModel
{
    [Display(Name = "Name or user name")]
    public string? Text { get; set; }

    [BindNever]
    public IReadOnlyList<AccountChoiceDto> Accounts { get; set; } = [];
}

/// <summary>A new external examiner has an account and no ID yet; a present one has an ID.</summary>
public sealed class ExternalExaminerViewModel
{
    public int? Id { get; set; }

    public int? AccountId { get; set; }

    public string? RowVersion { get; set; }

    public string? UserName { get; set; }

    [Required(ErrorMessage = "Enter the name.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Choose the designation.")]
    [Display(Name = "Designation")]
    public string? Designation { get; set; }

    [Required(ErrorMessage = "Enter the university.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "University")]
    public string University { get; set; } = "";

    [Required(ErrorMessage = "Enter the department.")]
    [StringLength(150, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Department there")]
    public string DepartmentName { get; set; } = "";

    [Display(Name = "Offered for new seats and duties")]
    public bool IsActive { get; set; } = true;

    public SaveExternalExaminerRequest ToRequest() => new(Name, Designation!, University, DepartmentName, IsActive);
}
