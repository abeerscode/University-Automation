using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>The program of one department: added when it has none, otherwise its code and name changed.</summary>
public sealed class EditProgramViewModel
{
    public int DepartmentId { get; set; }

    /// <summary>Null while the department has no program.</summary>
    public int? ProgramId { get; set; }

    public string? RowVersion { get; set; }

    /// <summary>Shown only: the Facade reads the department by its ID.</summary>
    [BindNever]
    public DepartmentProgramDto? Department { get; set; }

    [Required(ErrorMessage = "Enter the program code, for example BSC-CSE.")]
    [StringLength(20, ErrorMessage = "The code is too long. Use at most {1} characters.")]
    [RegularExpression(@"^\s*[A-Za-z0-9][A-Za-z0-9\-\.]*\s*$", ErrorMessage = "Use letters, digits, hyphens and dots only, for example BSC-CSE.")]
    [Display(Name = "Program code")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Enter the program name as it is printed on documents.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Program name")]
    public string Name { get; set; } = "";
}
