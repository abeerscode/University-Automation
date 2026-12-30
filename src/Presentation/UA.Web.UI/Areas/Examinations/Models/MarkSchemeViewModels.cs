using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using UA.Facade.DTO.Examinations;
using UA.Web.UI.Infrastructure.Text;

namespace UA.Web.UI.Areas.Examinations.Models;

/// <summary>The words for the parts of a mark scheme (FR-EXM-11).</summary>
public static class MarkSchemeText
{
    public static string CourseType(string type) => type switch
    {
        "ProjectThesis" => "Project or thesis",
        "VivaVoce" => "Viva voce",
        _ => DisplayText.Words(type)
    };

    public static string Part(string type) => type == "SemesterFinal" ? "Semester-final examination" : DisplayText.Words(type);

    /// <summary>"Attendance 10.00, Continuous assessment 30.00, Semester-final examination 60.00".</summary>
    public static string Parts(IEnumerable<MarkSchemePartDto> parts) =>
        string.Join(", ", parts.Select(p => $"{Part(p.Type)} {DisplayText.Marks(p.MaxMarks)}"));
}

/// <summary>One part on the form. Empty marks: the scheme does not have the part.</summary>
public sealed class MarkSchemePartInput
{
    public string Type { get; set; } = "";

    [Range(0.01, 100, ErrorMessage = "Enter marks from {1} to {2}, or leave the part empty.")]
    public decimal? MaxMarks { get; set; }
}

/// <summary>What a new scheme and a new version have in common.</summary>
public abstract class MarkSchemePartsForm
{
    public List<MarkSchemePartInput> Parts { get; set; } = [];

    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the decision (optional)")]
    public string? ReferenceNo { get; set; }

    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason (optional)")]
    public string? Reason { get; set; }

    [BindNever]
    public string CourseTypeText { get; set; } = "";

    public IReadOnlyList<MarkSchemePartDto> FilledIn() =>
        [.. Parts.Where(p => p.MaxMarks is not null).Select(p => new MarkSchemePartDto(p.Type, p.MaxMarks!.Value))];
}

/// <summary>A new version of a scheme.</summary>
public sealed class ChangeMarkSchemeViewModel : MarkSchemePartsForm
{
    public int Id { get; set; }

    /// <summary>The version the user saw, so that two people do not overwrite each other.</summary>
    public int LastVersionNo { get; set; }

    [BindNever]
    public MarkSchemeDetailsDto? Scheme { get; set; }
}

/// <summary>Another scheme: first the course type, then its parts.</summary>
public sealed class AddMarkSchemeViewModel : MarkSchemePartsForm
{
    [Required(ErrorMessage = "Choose the department.")]
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Required(ErrorMessage = "Choose the course type.")]
    [Display(Name = "Course type")]
    public string CourseType { get; set; } = "";

    [Required(ErrorMessage = "Enter a name for the scheme.")]
    [StringLength(100, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = "";

    [BindNever]
    public IReadOnlyList<SelectListItem> Departments { get; set; } = [];
}

/// <summary>The name of a scheme, and whether new curricula may use it.</summary>
public sealed class EditMarkSchemeViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter a name for the scheme.")]
    [StringLength(100, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Display(Name = "New curricula may use this scheme")]
    public bool IsActive { get; set; }
}
