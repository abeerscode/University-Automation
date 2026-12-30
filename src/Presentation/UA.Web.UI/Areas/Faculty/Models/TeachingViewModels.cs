using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Faculty;

namespace UA.Web.UI.Areas.Faculty.Models;

/// <summary>The choices of teachers and parts on the forms of FR-FAC-05 and FR-FAC-10.</summary>
public static class TeacherChoices
{
    /// <summary>Stands for the teacher who is being assigned with the same form.</summary>
    public const int NewTeacher = 0;

    /// <summary>The teachers under the code of their department.</summary>
    public static IReadOnlyList<SelectListItem> ByDepartment(IReadOnlyList<TeacherChoiceDto> choices)
    {
        var groups = choices.Select(c => c.DepartmentCode).Distinct().ToDictionary(code => code, code => new SelectListGroup { Name = code });
        return
        [
            .. choices.Select(c => new SelectListItem($"{c.Name}, {EmployeeChoices.TextOf(EmployeeChoices.Designations, c.Designation).ToLowerInvariant()}",
                c.FacultyId.ToString(CultureInfo.InvariantCulture)) { Group = groups[c.DepartmentCode] })
        ];
    }

    /// <summary>"CSE 1101, CSE 2026, section A".</summary>
    public static string NameOf(OfferingTeachersDto offering) =>
        $"{offering.CourseCode}, {offering.ProgramCode} {offering.AdmissionYear}, section {offering.SectionName}";
}

/// <summary>The filter line and one page of offerings with their teachers.</summary>
public sealed class OfferingTeacherListViewModel
{
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    [Display(Name = "Batch (admission year)")]
    public int? AdmissionYear { get; set; }

    [StringLength(100)]
    [Display(Name = "Course or teacher")]
    public string? Text { get; set; }

    [Display(Name = "Only without a teacher")]
    public bool OnlyWithoutTeacher { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public IReadOnlyList<OfferingTermDto> Terms { get; set; } = [];

    /// <summary>Null when no semester is published yet.</summary>
    [BindNever]
    public OfferingTeacherListDto? Result { get; set; }
}

/// <summary>The part of the form that divides a shared offering: one teacher for each part.</summary>
public sealed record DivisionViewModel(IReadOnlyList<TeachingPartDto> Parts, IReadOnlyList<SelectListItem> Teachers, IReadOnlyDictionary<string, int?> Chosen);

/// <summary>What every form about the teachers of one offering sends back.</summary>
public abstract class OfferingTeacherForm
{
    public string RowVersion { get; set; } = "";

    /// <summary>The teacher of each part by its key; needed once two or more teach the offering.</summary>
    public Dictionary<string, int?> Division { get; set; } = [];

    [BindNever]
    public OfferingTeachersDto? Offering { get; set; }

    /// <summary>The division with the real person in the place of <see cref="TeacherChoices.NewTeacher"/>.</summary>
    /// <param name="newTeacherId">The person who is being assigned.</param>
    public IReadOnlyDictionary<string, int> DivisionFor(int newTeacherId) => Division.Where(d => d.Value is not null)
        .ToDictionary(d => d.Key, d => d.Value!.Value == TeacherChoices.NewTeacher ? newTeacherId : d.Value.Value);

    /// <summary>The form part for the teachers who hold the offering after the change; what somebody else had is open.</summary>
    /// <param name="teachers">With <see cref="TeacherChoices.NewTeacher"/> for a person who is not assigned yet.</param>
    public DivisionViewModel DivisionPart(IReadOnlyList<(int Id, string Name)> teachers) => new(Offering!.Parts,
        [.. teachers.Select(t => new SelectListItem(t.Name, t.Id.ToString(CultureInfo.InvariantCulture)))],
        Offering.Parts.ToDictionary(p => p.Key, p => Division.TryGetValue(p.Key, out var chosen) ? chosen
            : p.FacultyId is { } holder && teachers.Any(t => t.Id == holder) ? holder : null));
}

public sealed class AssignTeacherViewModel : OfferingTeacherForm
{
    public int OfferingId { get; set; }

    [Required(ErrorMessage = "Choose the teacher.")]
    [Display(Name = "Teacher")]
    public int? FacultyId { get; set; }

    [StringLength(50)]
    [Display(Name = "Approval reference")]
    public string? ApprovalReference { get; set; }

    [BindNever]
    public IReadOnlyList<TeacherChoiceDto> Choices { get; set; } = [];
}

public sealed class DivideOfferingViewModel : OfferingTeacherForm
{
    public int OfferingId { get; set; }
}

public sealed class ReplaceTeacherViewModel : OfferingTeacherForm
{
    public int OfferingId { get; set; }

    public int AssignmentId { get; set; }

    [Required(ErrorMessage = "Choose the new teacher.")]
    [Display(Name = "New teacher")]
    public int? FacultyId { get; set; }

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [StringLength(50)]
    [Display(Name = "Approval reference")]
    public string? ApprovalReference { get; set; }

    [BindNever]
    public CurrentTeacherDto? Teacher { get; set; }

    [BindNever]
    public IReadOnlyList<TeacherChoiceDto> Choices { get; set; } = [];
}

public sealed class EndTeacherViewModel : OfferingTeacherForm
{
    public int OfferingId { get; set; }

    public int AssignmentId { get; set; }

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public CurrentTeacherDto? Teacher { get; set; }
}

public sealed class AssignMentorViewModel
{
    public int SectionId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Choose the mentor.")]
    [Display(Name = "Mentor")]
    public int? FacultyId { get; set; }

    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason for the change")]
    public string? Reason { get; set; }

    [BindNever]
    public MentorDto? Mentor { get; set; }
}

public sealed class EndMentorViewModel
{
    public int SectionId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public MentorDto? Mentor { get; set; }
}

/// <summary>The filter line and one page of the teaching load.</summary>
public sealed class LoadViewModel
{
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [StringLength(100)]
    [Display(Name = "Name or employee reference")]
    public string? Text { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public TeachingLoadPageDto? Result { get; set; }
}
