using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>The filter line and one page of curriculum versions.</summary>
public sealed class CurriculumListViewModel
{
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Status")]
    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    public PagedResult<CurriculumListItemDto>? Result { get; set; }
}

/// <summary>A new draft, empty or as a copy of another version.</summary>
public sealed class CreateCurriculumViewModel
{
    [Required(ErrorMessage = "Choose the program.")]
    [Display(Name = "Program")]
    public int? ProgramId { get; set; }

    [Required(ErrorMessage = "Enter the first admission year, for example 2027.")]
    [Range(2000, 2100, ErrorMessage = "Enter a year from {1} to {2}.")]
    [Display(Name = "First admission year")]
    public short? EffectiveFromYear { get; set; }

    [Display(Name = "Start from")]
    public int? CopyFromVersionId { get; set; }

    [BindNever]
    public CurriculumCreateOptionsDto? Options { get; set; }
}

/// <summary>Changes the first admission year of a draft.</summary>
public sealed class CurriculumYearViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the first admission year, for example 2027.")]
    [Range(2000, 2100, ErrorMessage = "Enter a year from {1} to {2}.")]
    [Display(Name = "First admission year")]
    public short? EffectiveFromYear { get; set; }

    [BindNever]
    public CurriculumVersionDto? Version { get; set; }
}

/// <summary>A course of a draft: added or changed.</summary>
public sealed class CurriculumCourseViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    /// <summary>Null for a new course.</summary>
    public int? LineId { get; set; }

    [Required(ErrorMessage = "Enter the course code, for example CSE 1101.")]
    [StringLength(20, ErrorMessage = "The code is too long. Use at most {1} characters.")]
    [Display(Name = "Course code")]
    public string CourseCode { get; set; } = "";

    [Required(ErrorMessage = "Enter the course title.")]
    [StringLength(200, ErrorMessage = "The title is too long. Use at most {1} characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Enter the credits, for example 3 or 1.5.")]
    [Range(0.1, 999.9, ErrorMessage = "Enter credits from {1} to {2}.")]
    [Display(Name = "Credits")]
    public decimal? Credits { get; set; }

    [Range(1, 4, ErrorMessage = "Choose Year 1 to 4.")]
    [Display(Name = "Year")]
    public int YearNo { get; set; } = 1;

    [Range(1, 2, ErrorMessage = "Choose Semester 1 or 2.")]
    [Display(Name = "Semester")]
    public int SemesterNo { get; set; } = 1;

    [Range(1, 2, ErrorMessage = "Choose one or two semesters.")]
    [Display(Name = "Runs over")]
    public int DurationSemesters { get; set; } = 1;

    [Required(ErrorMessage = "Choose the mark scheme; it also gives the type of the course.")]
    [Display(Name = "Mark scheme and type")]
    public int? MarkSchemeId { get; set; }

    [BindNever]
    public CurriculumVersionDto? Version { get; set; }

    [BindNever]
    public IReadOnlyList<MarkSchemeOptionDto> MarkSchemes { get; set; } = [];
}

/// <summary>The prerequisites of one course of a draft (BR-08).</summary>
public sealed class CurriculumPrerequisitesViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    public int LineId { get; set; }

    public List<int> RequiredLineIds { get; set; } = [];

    [BindNever]
    public CurriculumVersionDto? Version { get; set; }
}

/// <summary>Confirms the removal of a course from a draft.</summary>
public sealed class RemoveCurriculumCourseViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    public int LineId { get; set; }

    [BindNever]
    public CurriculumVersionDto? Version { get; set; }
}

/// <summary>Records the Academic Council's approval (BR-41).</summary>
public sealed class ApproveCurriculumViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the reference number of the Academic Council's decision.")]
    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the decision")]
    public string ReferenceNo { get; set; } = "";

    [BindNever]
    public CurriculumVersionDto? Version { get; set; }
}

/// <summary>Withdraws a draft, or an approved version that no batch follows.</summary>
public sealed class WithdrawCurriculumViewModel
{
    public int VersionId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Write why the version is withdrawn.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public CurriculumVersionDto? Version { get; set; }
}
