using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Framework.Common;
using UA.Web.UI.Infrastructure.Text;

namespace UA.Web.UI.Areas.Examinations.Models;

/// <summary>The words for in-course marks (FR-EXM-12).</summary>
public static class MarkText
{
    public static IReadOnlyList<SelectListItem> Kinds { get; } = [new("Class test", "ClassTest"), new("Mid-semester test", "MidSemesterTest"), new("Assignment", "Assignment")];

    public static IReadOnlyList<SelectListItem> Causes { get; } = [new("Illness", "Illness"), new("Accident", "Accident"), new("Bereavement", "Bereavement")];

    /// <summary>How the marks of a part come about.</summary>
    public static string Rule(bool hasTests, int held, int counted, decimal maxMarks) =>
        !hasTests ? $"{DisplayText.Marks(maxMarks)} marks" : $"{DisplayText.Marks(maxMarks)} marks: the average of the best {counted} of {held} tests";

    public static string Mark(MarkCellDto? mark) => mark is null ? "–" : mark.IsAbsent ? "Absent" : DisplayText.Marks(mark.Marks) + (mark.IsMakeUp ? " (make-up)" : "");

    public static Dictionary<string, string> Route(int offeringId, AssessmentDto assessment)
    {
        var route = new Dictionary<string, string> { ["OfferingId"] = $"{offeringId}", ["Part"] = assessment.Part };
        if (assessment.Id is { } id)
            route["AssessmentId"] = $"{id}";
        return route;
    }
}

/// <summary>Names the test or the part whose marks a form changes.</summary>
public abstract class AssessmentFormViewModel
{
    public int OfferingId { get; set; }

    public string Part { get; set; } = "";

    public int? AssessmentId { get; set; }

    public string? RowVersion { get; set; }

    [BindNever]
    public MarkSheetDto? Sheet { get; set; }

    public AssessmentKey Key => new(OfferingId, Part, AssessmentId);
}

public sealed class MarkSheetViewModel : AssessmentFormViewModel, IValidatableObject
{
    public List<MarkRowViewModel> Rows { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => Rows.Select((row, i) => (row, i)).Where(r => r.row is { Marks: null, IsAbsent: false })
        .Select(r => new ValidationResult("Enter the marks, or choose absent.", [$"Rows[{r.i}].Marks"]));
}

public sealed class MarkRowViewModel
{
    public string StudentId { get; set; } = "";

    public decimal? Marks { get; set; }

    public bool IsAbsent { get; set; }
}

public sealed class MarkImportViewModel : AssessmentFormViewModel
{
    [Required(ErrorMessage = "Choose the file.")]
    [Display(Name = "File with the marks")]
    public IFormFile? File { get; set; }

    [BindNever]
    public MarkImportDto? Result { get; set; }
}

public sealed class TestViewModel
{
    public int OfferingId { get; set; }

    public int? AssessmentId { get; set; }

    public string? RowVersion { get; set; }

    [Required(ErrorMessage = "Choose the kind of the test.")]
    [Display(Name = "Kind")]
    public string Kind { get; set; } = "ClassTest";

    [Required(ErrorMessage = "Enter the day of the test.")]
    [DataType(DataType.Date)]
    [Display(Name = "Held on")]
    public DateOnly? HeldOn { get; set; }

    [Required(ErrorMessage = "Enter out of how many marks the test is.")]
    [Display(Name = "Marked out of")]
    public decimal? MaxMarks { get; set; }

    [BindNever]
    public MarkingCourseDto? Course { get; set; }

    [BindNever]
    public AssessmentDto? Test { get; set; }
}

public sealed class TakeOutTestViewModel
{
    public int OfferingId { get; set; }

    public int AssessmentId { get; set; }

    public string? RowVersion { get; set; }

    [BindNever]
    public MarkingCourseDto? Course { get; set; }

    [BindNever]
    public AssessmentDto? Test { get; set; }
}

public sealed class MakeUpTestsViewModel
{
    [Display(Name = "Status")]
    public string? State { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public PagedResult<MakeUpTestDto>? Result { get; set; }
}

/// <summary>First the student, then the missed test.</summary>
public sealed class RequestMakeUpViewModel
{
    [Required(ErrorMessage = "Enter the student ID.")]
    [Display(Name = "Student ID")]
    public string? StudentId { get; set; }

    [Required(ErrorMessage = "Choose the missed test.")]
    [Display(Name = "Missed test")]
    public int? AssessmentId { get; set; }

    [Required(ErrorMessage = "Choose the cause.")]
    [Display(Name = "Cause")]
    public string? Cause { get; set; }

    [Display(Name = "Evidence")]
    public IFormFile? Evidence { get; set; }

    [BindNever]
    public MissedTestsDto? Missed { get; set; }
}

public sealed class DecideMakeUpViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    [Display(Name = "Reference number of the approval")]
    public string? ApprovalNo { get; set; }

    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string? Reason { get; set; }

    [BindNever]
    public MakeUpTestDto? Request { get; set; }
}
