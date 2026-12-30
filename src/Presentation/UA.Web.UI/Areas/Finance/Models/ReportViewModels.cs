using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Finance;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Finance.Models;

/// <summary>The filter line and the rows of the collection report.</summary>
public sealed class CollectionViewModel
{
    [Display(Name = "From"), DataType(DataType.Date)]
    public DateOnly? From { get; set; }

    [Display(Name = "To"), DataType(DataType.Date)]
    public DateOnly? To { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "One line per")]
    public string? GroupBy { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public PagedResult<CollectionRowDto>? Rows { get; set; }

    /// <summary>Null when the days cannot be used.</summary>
    [BindNever]
    public CollectionReportDto? Result { get; set; }

    /// <summary>Without days: the present month until today.</summary>
    public CollectionRequest ToRequest(DateOnly today)
    {
        var to = To ?? today;
        return new CollectionRequest(From ?? new DateOnly(to.Year, to.Month, 1), to, DepartmentId, GroupBy);
    }
}

/// <summary>The filter line, the sections and one page of students with open dues.</summary>
public sealed class DuesViewModel
{
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Batch")]
    public int? AdmissionYear { get; set; }

    [Display(Name = "Section")]
    public string? Section { get; set; }

    [Display(Name = "Student ID or name")]
    public string? Text { get; set; }

    [Display(Name = "One line per")]
    public string? By { get; set; }

    [Display(Name = "Only overdue")]
    public bool OnlyOverdue { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public DuesReportDto? Result { get; set; }

    public DuesRequest ToRequest() => new(DepartmentId, AdmissionYear, Section, OnlyOverdue, Text, Page, By == "Section");
}

public sealed class WaiverListViewModel
{
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public WaiverReportDto? Result { get; set; }
}
