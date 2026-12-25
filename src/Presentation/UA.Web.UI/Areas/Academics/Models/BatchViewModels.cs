using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>The words for a batch (FR-ACA-06).</summary>
public static class BatchText
{
    public static string Name(string programCode, int admissionYear) => $"{programCode}, batch of {admissionYear}";

    /// <summary>The semester a batch studies now; a year after the present one has not started yet.</summary>
    public static string Now(int? yearNo, int? semesterNo, int admissionYear, int presentYear) =>
        yearNo is not null ? $"Year {yearNo}, Semester {semesterNo}" : admissionYear > presentYear ? "Not started" : "After Year 4";
}

/// <summary>The filter line and one page of batches.</summary>
public sealed class BatchListViewModel
{
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Admission year")]
    public int? AdmissionYear { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public PagedResult<BatchListItemDto>? Result { get; set; }

    /// <summary>For the Registrar: the programs without a batch of this year, and why.</summary>
    [BindNever]
    public IReadOnlyList<BatchPlanDto> Missing { get; set; } = [];
}

/// <summary>The batches that the Registrar is about to make.</summary>
public sealed class CreateBatchesViewModel
{
    [Required(ErrorMessage = "Choose the admission year.")]
    [Display(Name = "Admission year")]
    public int? AdmissionYear { get; set; }

    /// <summary>The values that the page showed.</summary>
    public List<string> Stamps { get; set; } = [];

    [BindNever]
    public IReadOnlyList<BatchPlanDto> Plan { get; set; } = [];
}
