using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Examinations;
using UA.Web.UI.Infrastructure.TagHelpers;

namespace UA.Web.UI.Areas.Examinations.Models;

/// <summary>The words for the exam entry form (FR-EXM-04).</summary>
public static class EntryText
{
    /// <summary>In the order of the boxes and the filter.</summary>
    public static IReadOnlyList<string> States { get; } = ["Submitted", "Late", "Missing", "Cancelled"];

    public static string State(string state) => state switch { "Late" => "Submitted late", "Missing" => "Not submitted", _ => state };

    public static LabelState Label(string state) => state switch { "Submitted" or "Late" => LabelState.On, "Missing" => LabelState.Wait, _ => LabelState.Bad };

    public static string Type(string entryType) => entryType == "Special" ? "Special examination" : entryType;
}

/// <summary>The form that a student submits.</summary>
public sealed class MyEntryFormViewModel
{
    public int ExamId { get; set; }

    /// <summary>The chosen courses to sit again.</summary>
    public int[] Courses { get; set; } = [];

    /// <summary>What the page said, so that nobody is charged a fine that was not shown.</summary>
    public decimal? LateFine { get; set; }

    [BindNever]
    public IReadOnlyList<MyExamEntryDto> Entries { get; set; } = [];
}

public sealed class EntryFormListViewModel
{
    [Display(Name = "Examination")]
    public int? ExamId { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Status")]
    public string? State { get; set; }

    [Display(Name = "Student ID or name")]
    public string? Text { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public ExamEntryPageDto? Result { get; set; }
}
