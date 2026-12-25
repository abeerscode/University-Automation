using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>The filter line and one page of offerings. Without a semester it shows the present one, or else the newest.</summary>
public sealed class OfferingListViewModel
{
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Batch (admission year)")]
    public int? AdmissionYear { get; set; }

    [Display(Name = "Course code or title")]
    public string? Text { get; set; }

    [Display(Name = "Status")]
    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public IReadOnlyList<OfferingTermDto> Terms { get; set; } = [];

    /// <summary>Null when no semester is published yet.</summary>
    [BindNever]
    public OfferingTermDto? Term { get; set; }

    [BindNever]
    public PagedResult<OfferingListItemDto>? Result { get; set; }
}

/// <summary>What the generation is about to add.</summary>
public sealed class GenerateOfferingsViewModel
{
    public int TermId { get; set; }

    [BindNever]
    public OfferingTermDto? Term { get; set; }

    [BindNever]
    public IReadOnlyList<OfferingPlanDto> Plan { get; set; } = [];
}

/// <summary>Another course for one section: first the section, then a course of its curriculum.</summary>
public sealed class AddOfferingViewModel
{
    public int TermId { get; set; }

    [Required(ErrorMessage = "Choose the section.")]
    [Display(Name = "Section")]
    public int? SectionId { get; set; }

    [Required(ErrorMessage = "Choose the course.")]
    [Display(Name = "Course")]
    public int? CurriculumCourseId { get; set; }

    [BindNever]
    public OfferingTermDto? Term { get; set; }

    [BindNever]
    public OfferingOptionsDto Options { get; set; } = new([], []);
}

public sealed class CancelOfferingViewModel
{
    public int OfferingId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public OfferingDto? Offering { get; set; }
}
