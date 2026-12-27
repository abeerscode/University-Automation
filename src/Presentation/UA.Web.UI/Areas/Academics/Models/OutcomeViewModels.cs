using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>A program educational objective: added or changed (FR-ACA-03).</summary>
public sealed class ObjectiveViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    /// <summary>Null for a new objective.</summary>
    public int? OutcomeId { get; set; }

    [Required(ErrorMessage = "Enter the number, for example 1 for PEO1.")]
    [Range(1, 255, ErrorMessage = "Enter a number from {1} to {2}.")]
    [Display(Name = "Number")]
    public int? Number { get; set; }

    [Required(ErrorMessage = "Enter the objective.")]
    [StringLength(1000, ErrorMessage = "The text is too long. Use at most {1} characters.")]
    [Display(Name = "Objective")]
    public string Description { get; set; } = "";

    [BindNever]
    public OutcomeVersionDto? Version { get; set; }
}

/// <summary>A program outcome: added or changed (FR-ACA-03).</summary>
public sealed class ProgramOutcomeViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    /// <summary>Null for a new outcome.</summary>
    public int? OutcomeId { get; set; }

    [Required(ErrorMessage = "Enter the number, for example 1 for PO1.")]
    [Range(1, 255, ErrorMessage = "Enter a number from {1} to {2}.")]
    [Display(Name = "Number")]
    public int? Number { get; set; }

    [Required(ErrorMessage = "Enter the title, for example Engineering knowledge.")]
    [StringLength(200, ErrorMessage = "The title is too long. Use at most {1} characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = "";

    [StringLength(1000, ErrorMessage = "The description is too long. Use at most {1} characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [BindNever]
    public OutcomeVersionDto? Version { get; set; }
}

/// <summary>A course outcome with its mapping to the program outcomes: added or changed (FR-ACA-03).</summary>
public sealed class CourseOutcomeViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    public int LineId { get; set; }

    /// <summary>Null for a new outcome.</summary>
    public int? OutcomeId { get; set; }

    [Required(ErrorMessage = "Enter the number, for example 1 for CO1.")]
    [Range(1, 255, ErrorMessage = "Enter a number from {1} to {2}.")]
    [Display(Name = "Number")]
    public int? Number { get; set; }

    [Required(ErrorMessage = "Enter the course outcome.")]
    [StringLength(1000, ErrorMessage = "The text is too long. Use at most {1} characters.")]
    [Display(Name = "Course outcome")]
    public string Description { get; set; } = "";

    public List<OutcomeMappingRow> Mappings { get; set; } = [];

    [BindNever]
    public CourseOutcomesDto? Course { get; set; }
}

/// <summary>The strength for one program outcome.</summary>
public sealed class OutcomeMappingRow
{
    public int ProgramOutcomeId { get; set; }

    /// <summary>Null: not mapped.</summary>
    [Range(1, 3, ErrorMessage = "Choose a strength from {1} to {2}, or \"Not mapped\".")]
    [Display(Name = "Strength")]
    public int? Strength { get; set; }
}

/// <summary>Confirms that an objective or outcome is removed or switched off, or switches it on again.</summary>
public sealed class OutcomeLineViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    public OutcomeKind Kind { get; set; }

    public int OutcomeId { get; set; }

    /// <summary>The course, for a course outcome.</summary>
    public int? LineId { get; set; }

    /// <summary>Asked for only when the line is switched off, not when it leaves a draft.</summary>
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string? Reason { get; set; }

    [BindNever]
    public OutcomeVersionDto? Version { get; set; }

    /// <summary>For example PO3.</summary>
    [BindNever]
    public string Name { get; set; } = "";

    [BindNever]
    public string Text { get; set; } = "";
}

/// <summary>One table of objectives or outcomes, for the shared part <c>_OutcomeLines</c>.</summary>
/// <param name="Prefix">PEO, PO or CO.</param>
/// <param name="LineId">The course, for course outcomes.</param>
public sealed record OutcomeLinesViewModel(
    OutcomeVersionDto Version, OutcomeKind Kind, string Prefix, string TextHeading, IReadOnlyList<OutcomeLineDto> Lines, string EmptyText, int? LineId = null)
{
    /// <summary>The program outcomes that get a column with the strength; empty for the other tables.</summary>
    public IReadOnlyList<OutcomeLineDto> MappedTo { get; init; } = [];

    public IReadOnlyList<CourseOutcomeDto> CourseOutcomes { get; init; } = [];

    /// <summary>Null when the course outcome is not mapped to the program outcome.</summary>
    public int? StrengthOf(int courseOutcomeId, int programOutcomeId) =>
        CourseOutcomes.Single(o => o.Id == courseOutcomeId).Strengths.TryGetValue(programOutcomeId, out var strength) ? strength : null;
}
