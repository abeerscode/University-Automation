using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>The filter line and one page of registrations.</summary>
public sealed class RegistrationListViewModel
{
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Batch")]
    public int? AdmissionYear { get; set; }

    [Display(Name = "Section")]
    public string? Section { get; set; }

    [Display(Name = "State")]
    public string? State { get; set; }

    [Display(Name = "Student ID or name")]
    public string? Text { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public RegistrationPageDto? Result { get; set; }

    public RegistrationSearchRequest ToRequest() => new(TermId, DepartmentId, AdmissionYear, Section, State, Text, Page);
}

public static class RegistrationText
{
    /// <summary>The order of the filter and of the number boxes.</summary>
    public static IReadOnlyList<string> States { get; } = ["Provisional", "Submitted", "Confirmed", "Unregistered", "NotOpened", "Cancelled"];

    public static string State(string state) => state == "NotOpened" ? "No registration" : state;
}
