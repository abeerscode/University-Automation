using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using UA.Facade.DTO.Examinations;
using UA.Web.UI.Areas.Faculty.Models;

namespace UA.Web.UI.Areas.Examinations.Models;

/// <summary>The words for committees, duties and examinations (FR-EXM-01 to FR-EXM-03).</summary>
public static class ExamText
{
    public static IReadOnlyList<SelectListItem> Causes => [new("Conflict of interest, for example a close relative of an examinee", "ConflictOfInterest"), new("Not available", "Unavailable"), new("Entered by mistake", "EnteredByMistake")];

    public static string Cause(string cause) => cause switch { "ConflictOfInterest" => "Conflict of interest", "Unavailable" => "Not available", _ => "Entered by mistake" };

    public static string EventType(string type) => type == "SemesterFinal" ? "Semester final" : "Special examination";

    public static string Seat(string role) => role switch { "Chairman" => "Chairman", "Internal" => "Internal member", _ => "External member" };

    public static string Duty(string type) => type switch
    {
        "QuestionSetter" => "Question setter",
        "FirstExaminer" => "First examiner",
        "SecondExaminer" => "Second examiner",
        "ThirdExaminer" => "Third examiner",
        "VivaExaminer" => "Viva examiner",
        "CommitteeChairman" => "Chairman of the committee",
        "CommitteeMember" => "Member of the committee",
        _ => type
    };

    /// <summary>"Part A, section B"; empty for the whole paper of all sections.</summary>
    public static string Scripts(string? part, string? section)
    {
        var text = string.Join(", ", new[] { part is null ? null : $"Part {part}", section is null ? null : $"section {section}" }.OfType<string>());
        return text.Length == 0 ? "" : char.ToUpperInvariant(text[0]) + text[1..];
    }

    public static string Designation(string value) => EmployeeChoices.TextOf(EmployeeChoices.Designations, value);

    /// <summary>"CSE 2026, Year 1, Semester 2".</summary>
    public static string NameOf(CommitteeDto committee) => $"{committee.ProgramCode} {committee.AdmissionYear}, Year {committee.YearNo}, Semester {committee.SemesterNo}";

    /// <summary>The people under their department or university.</summary>
    public static IReadOnlyList<SelectListItem> People(IReadOnlyList<ExamPersonDto> people)
    {
        var groups = people.Select(p => p.Affiliation).Distinct().ToDictionary(name => name, name => new SelectListGroup { Name = name });
        return [.. people.Select(p => new SelectListItem($"{p.Name}, {Designation(p.Designation).ToLowerInvariant()}", p.Key) { Group = groups[p.Affiliation] })];
    }
}

/// <summary>One grade on the form. Empty marks and points: the scale does not have the grade.</summary>
public sealed class GradeLineInput
{
    public string Letter { get; set; } = "";

    [Range(0, 99.99, ErrorMessage = "Enter marks from {1} to {2}.")]
    public decimal? LowerBound { get; set; }

    [Range(0, 4, ErrorMessage = "Enter points from {1} to {2}.")]
    public decimal? Point { get; set; }
}

public sealed class GradingScaleViewModel
{
    public int DepartmentId { get; set; }

    public int VersionNo { get; set; }

    public List<GradeLineInput> Grades { get; set; } = [];

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason for the change")]
    public string Reason { get; set; } = "";

    [StringLength(50)]
    [Display(Name = "Approval reference")]
    public string? ApprovalReference { get; set; }

    [BindNever]
    public GradingScaleDto? Department { get; set; }
}

public sealed class CreateExamViewModel
{
    /// <summary>The semester and the kind of examination, for example "3-SemesterFinal".</summary>
    [Required(ErrorMessage = "Choose the examination.")]
    [Display(Name = "Examination")]
    public string? Choice { get; set; }

    [BindNever]
    public IReadOnlyList<ExamTermChoiceDto> Terms { get; set; } = [];
}

public sealed class CancelExamViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public ExamEventDto? Exam { get; set; }
}

public sealed class CommitteeListViewModel
{
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public CommitteeListDto? Result { get; set; }
}

public sealed class FormCommitteeViewModel
{
    public int BatchId { get; set; }

    public int TermId { get; set; }

    [Required(ErrorMessage = "Enter the reference number of the approval.")]
    [StringLength(50)]
    [Display(Name = "Approval reference")]
    public string ApprovalReference { get; set; } = "";

    [Required(ErrorMessage = "Choose the chairman.")]
    [Display(Name = "Chairman")]
    public string? Chairman { get; set; }

    [Required(ErrorMessage = "Choose the first internal member.")]
    [Display(Name = "Internal member 1")]
    public string? Internal1 { get; set; }

    [Required(ErrorMessage = "Choose the second internal member.")]
    [Display(Name = "Internal member 2")]
    public string? Internal2 { get; set; }

    [Required(ErrorMessage = "Choose the third internal member.")]
    [Display(Name = "Internal member 3")]
    public string? Internal3 { get; set; }

    [Required(ErrorMessage = "Choose the external member.")]
    [Display(Name = "External member")]
    public string? External { get; set; }

    [BindNever]
    public CommitteeFormDto? Batch { get; set; }
}

public sealed class ReplaceMemberViewModel
{
    public int Id { get; set; }

    public int MemberId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Choose the new member.")]
    [Display(Name = "New member")]
    public string? Person { get; set; }

    [Required(ErrorMessage = "Choose why the member leaves.")]
    [Display(Name = "Cause")]
    public string? Cause { get; set; }

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [Required(ErrorMessage = "Enter the reference number of the approval.")]
    [StringLength(50)]
    [Display(Name = "Approval reference")]
    public string ApprovalReference { get; set; } = "";

    [BindNever]
    public CommitteeDto? Committee { get; set; }

    [BindNever]
    public CommitteeMemberDto? Member { get; set; }

    [BindNever]
    public IReadOnlyList<ExamPersonDto> People { get; set; } = [];
}

public sealed class AssignDutyViewModel
{
    public int Id { get; set; }

    public int? CourseId { get; set; }

    public string Type { get; set; } = "";

    public string RowVersion { get; set; } = "";

    [Display(Name = "Part of the paper")]
    public string? Part { get; set; }

    [Display(Name = "Scripts")]
    public int? SectionId { get; set; }

    [Required(ErrorMessage = "Choose the person.")]
    [Display(Name = "Person")]
    public string? Person { get; set; }

    [BindNever]
    public DutyFormDto? Form { get; set; }
}

public sealed class EndDutyViewModel
{
    public int Id { get; set; }

    public int DutyId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public CommitteeDto? Committee { get; set; }

    [BindNever]
    public ExamDutyDto? Duty { get; set; }

    /// <summary>Null for a tabulator.</summary>
    [BindNever]
    public ExamCourseDutiesDto? Course { get; set; }
}

/// <summary>An action on the whole committee that needs no input.</summary>
public sealed class CommitteeActionViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    [BindNever]
    public CommitteeDto? Committee { get; set; }
}
