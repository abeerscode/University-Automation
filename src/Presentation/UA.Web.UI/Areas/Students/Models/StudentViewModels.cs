using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Students;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Students.Models;

/// <summary>The choices of the forms and filters, with the words people use.</summary>
public static class StudentChoices
{
    private static readonly string[] BloodGroupNames = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];

    public static IReadOnlyList<SelectListItem> Statuses =>
    [
        new("Active", "Active"), new("Awaiting readmission", "AwaitingReadmission"), new("Suspended", "Suspended"), new("Withdrawn", "Withdrawn"),
        new("Studentship cancelled", "StudentshipCancelled"), new("Expelled", "Expelled"), new("Graduated", "Graduated"), new("Alumni", "Alumni")
    ];

    public static IReadOnlyList<SelectListItem> Semesters =>
    [
        .. from year in Enumerable.Range(1, 4) from semester in Enumerable.Range(1, 2) select new SelectListItem($"Year {year}, semester {semester}", $"{year}-{semester}")
    ];

    public static IReadOnlyList<SelectListItem> Genders => [new("Male", "Male"), new("Female", "Female"), new("Other", "Other")];

    public static IReadOnlyList<SelectListItem> BloodGroups => [.. BloodGroupNames.Select(g => new SelectListItem(g, g))];

    public static IReadOnlyList<SelectListItem> IdentityNumberTypes => [new("NID", "NationalId"), new("Birth registration", "BirthRegistration")];

    public static IReadOnlyList<SelectListItem> SscNames => [new("SSC", "SSC"), new("Dakhil", "Dakhil"), new("O Level", "OLevel"), new("Foreign examination", "Foreign")];

    public static IReadOnlyList<SelectListItem> HscNames =>
        [new("HSC", "HSC"), new("Alim", "Alim"), new("Diploma", "Diploma"), new("A Level", "ALevel"), new("Foreign examination", "Foreign")];

    public static IReadOnlyList<SelectListItem> SemesterNumbers => [new("Semester 1", "1"), new("Semester 2", "2")];

    /// <summary>The choices for these statuses only.</summary>
    public static IEnumerable<SelectListItem> StatusesOf(IReadOnlyCollection<string> names) => Statuses.Where(s => names.Contains(s.Value));

    /// <summary>For example "B (38 of 45 seats taken)"; a full section is shown and cannot be chosen.</summary>
    public static SelectListItem SectionText(SectionSeatsDto section) =>
        new($"{section.Name} ({section.Students} of {section.Limit} seats taken)", section.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)) { Disabled = section.IsFull };

    /// <summary>The words for a stored value.</summary>
    public static string TextOf(IReadOnlyList<SelectListItem> choices, string? value) => choices.FirstOrDefault(c => c.Value == value)?.Text ?? "";

    public static string ExamText(PriorExamDto exam) => TextOf(exam.Level == "SSC" ? SscNames : HscNames, exam.Name);

    /// <summary>"3-1" becomes "Year 3, semester 1".</summary>
    public static string SemesterText(string? semester) => TextOf(Semesters, semester);
}

/// <summary>The filter line and one page of students.</summary>
public sealed class StudentListViewModel
{
    [StringLength(100)]
    [Display(Name = "Name or student ID")]
    public string? Text { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Batch")]
    public int? Batch { get; set; }

    [Display(Name = "Section")]
    public string? Section { get; set; }

    [Display(Name = "Year and semester")]
    public string? YearSemester { get; set; }

    [Display(Name = "Status")]
    public string? Status { get; set; }

    [Display(Name = "Missing data only")]
    public bool OnlyWithGaps { get; set; }

    public int Page { get; set; } = 1;

    public string? Sort { get; set; }

    public string? Dir { get; set; }

    public PagedResult<StudentListItemDto>? Result { get; set; }

    public StudentFilterChoicesDto? Choices { get; set; }

    internal StudentSearchRequest ToRequest() => new(Text, DepartmentId, Batch, Section, YearSemester, Status, OnlyWithGaps, Page, SortOrder.From(Sort, Dir));
}

/// <param name="Student">The record.</param>
/// <param name="Tab">The group that is open.</param>
/// <param name="IdentityNumber">Set only on the page that answers "Show the number".</param>
public sealed record StudentDetailsViewModel(StudentDto Student, string Tab, string? IdentityNumber = null)
{
    public const string Profile = "profile";
    public const string Exams = "exams";
    public const string Files = "documents";
    public const string History = "history";
    public const string Changes = "changes";

    /// <summary>Without the right to see the personal data there is only the history.</summary>
    public static StudentDetailsViewModel For(StudentDto student, string? tab)
    {
        string[] tabs = student.Personal is null ? [History] : [Profile, Exams, Files, History, Changes];
        return new StudentDetailsViewModel(student, tabs.Contains(tab) ? tab! : tabs[0]);
    }
}

/// <summary>What every change of a record has: the student and the paper approval (FR-STU-16).</summary>
public class RecordChangeViewModel
{
    public string Id { get; set; } = "";

    public string RowVersion { get; set; } = "";

    /// <summary>Shown only.</summary>
    public string? PersonName { get; set; }

    /// <summary>Shown only: some changes fill a gap, and those need no approval.</summary>
    internal virtual bool AlwaysNeedsApproval => false;

    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the approval")]
    public virtual string? ApprovalReferenceNo { get; set; }

    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason of the change")]
    public virtual string? Reason { get; set; }

    internal RecordChangeRequest ToChange() => new(Id, RowVersion, ApprovalReferenceNo, Reason);

    internal static T For<T>(T model, StudentDto student)
        where T : RecordChangeViewModel
    {
        (model.Id, model.RowVersion, model.PersonName) = (student.StudentId, student.RowVersion, student.NameEnglish);
        return model;
    }
}

public sealed class EditPersonViewModel : RecordChangeViewModel
{
    [Required(ErrorMessage = "Enter the name in English.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Name in English")]
    public string NameEnglish { get; set; } = "";

    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Name in Bangla")]
    public string? NameBangla { get; set; }

    [Required(ErrorMessage = "Enter the father's name.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Father's name")]
    public string FatherName { get; set; } = "";

    [Required(ErrorMessage = "Enter the mother's name.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Mother's name")]
    public string MotherName { get; set; } = "";

    [Required(ErrorMessage = "Enter the date of birth.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Choose the gender.")]
    [Display(Name = "Gender")]
    public string Gender { get; set; } = "";

    [Required(ErrorMessage = "Enter the nationality.")]
    [StringLength(50, ErrorMessage = "The nationality is too long. Use at most {1} characters.")]
    [Display(Name = "Nationality")]
    public string Nationality { get; set; } = "";

    [Display(Name = "Blood group")]
    public string? BloodGroup { get; set; }
}

/// <summary>What the import took from the old records (FR-STU-16).</summary>
public sealed class CorrectAdmissionViewModel : RecordChangeViewModel
{
    internal override bool AlwaysNeedsApproval => true;

    [Required(ErrorMessage = "Enter the date of the admission.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date of the admission")]
    public DateOnly? AdmissionDate { get; set; }

    [Required(ErrorMessage = "Enter the number of earlier readmissions, or 0.")]
    [Range(0, 9, ErrorMessage = "Enter a number from {1} to {2}.")]
    [Display(Name = "Earlier readmissions")]
    public int? EarlierReadmissions { get; set; }

    [Required(ErrorMessage = "Enter the reference number of the approval.")]
    public override string? ApprovalReferenceNo { get; set; }

    [Required(ErrorMessage = "Enter the reason of the correction.")]
    public override string? Reason { get; set; }
}

public sealed class EditAddressesViewModel : RecordChangeViewModel
{
    [StringLength(500, ErrorMessage = "The address is too long. Use at most {1} characters.")]
    [Display(Name = "Present address")]
    public string? PresentAddress { get; set; }

    [StringLength(500, ErrorMessage = "The address is too long. Use at most {1} characters.")]
    [Display(Name = "Permanent address")]
    public string? PermanentAddress { get; set; }
}

/// <summary>A guardian or an emergency contact.</summary>
public sealed class ContactPersonViewModel
{
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Name")]
    public string? Name { get; set; }

    [StringLength(50, ErrorMessage = "The relation is too long. Use at most {1} characters.")]
    [Display(Name = "Relation")]
    public string? Relation { get; set; }

    [RegularExpression(@"\+?[0-9]{8,19}", ErrorMessage = "This is not a mobile number. Use digits only, for example 01712345678.")]
    [Display(Name = "Mobile number")]
    public string? Mobile { get; set; }

    internal static ContactPersonViewModel From(ContactPersonDto contact) => new() { Name = contact.Name, Relation = contact.Relation, Mobile = contact.Mobile };

    internal ContactPersonDto ToDto() => new(Name, Relation, Mobile);
}

public sealed class EditContactsViewModel : RecordChangeViewModel
{
    public ContactPersonViewModel Guardian { get; set; } = new();

    public ContactPersonViewModel EmergencyContact { get; set; } = new();
}

public sealed class IdentityNumberViewModel : RecordChangeViewModel
{
    [Required(ErrorMessage = "Choose which number it is.")]
    [Display(Name = "Kind of number")]
    public string Type { get; set; } = "";

    [Required(ErrorMessage = "Enter the number.")]
    [StringLength(30, ErrorMessage = "The number is too long. It has 10 to 17 digits.")]
    [Display(Name = "Number")]
    public string Number { get; set; } = "";
}

public sealed class PriorExamViewModel : RecordChangeViewModel
{
    /// <summary>SSC or HSC.</summary>
    [RegularExpression("SSC|HSC", ErrorMessage = "Open the form again from the page of the student.")]
    public string Level { get; set; } = "SSC";

    [Required(ErrorMessage = "Choose the examination.")]
    [Display(Name = "Examination")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Enter the board, for example Dhaka.")]
    [StringLength(150, ErrorMessage = "The board is too long. Use at most {1} characters.")]
    [Display(Name = "Board or examining body")]
    public string Board { get; set; } = "";

    [StringLength(30, ErrorMessage = "The roll is too long. Use at most {1} characters.")]
    [Display(Name = "Roll")]
    public string? RollNo { get; set; }

    [StringLength(30, ErrorMessage = "The registration number is too long. Use at most {1} characters.")]
    [Display(Name = "Registration number")]
    public string? RegistrationNo { get; set; }

    [Required(ErrorMessage = "Enter the passing year.")]
    [Range(1980, 2100, ErrorMessage = "Enter a year from {1}, for example 2023.")]
    [Display(Name = "Passing year")]
    public int? PassingYear { get; set; }

    [StringLength(50, ErrorMessage = "The group is too long. Use at most {1} characters.")]
    [Display(Name = "Group")]
    public string? GroupName { get; set; }

    [Required(ErrorMessage = "Enter the GPA.")]
    [Range(typeof(decimal), "0", "5", ErrorMessage = "Enter a GPA from 0.00 to 5.00.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "GPA")]
    public decimal? Gpa { get; set; }

    [Required(ErrorMessage = "Enter the grade of each subject.")]
    [StringLength(5000, ErrorMessage = "The list is too long.")]
    [Display(Name = "Subject grades")]
    public string Subjects { get; set; } = "";

    internal PriorExamDto ToDto() => new(Level, Name, Board, RollNo, RegistrationNo, PassingYear!.Value, GroupName, Gpa!.Value, Subjects);
}

public sealed class StudentPictureViewModel : RecordChangeViewModel
{
    public StudentPicture Picture { get; set; }

    [Required(ErrorMessage = "Choose the file.")]
    [Display(Name = "File")]
    public IFormFile? File { get; set; }
}

public sealed class AddDocumentViewModel : RecordChangeViewModel
{
    [Required(ErrorMessage = "Enter a title, for example HSC certificate.")]
    [StringLength(200, ErrorMessage = "The title is too long. Use at most {1} characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Choose the file.")]
    [Display(Name = "File")]
    public IFormFile? File { get; set; }
}

/// <summary>A form that always needs the paper decision (BR-41).</summary>
public abstract class DecisionViewModel : RecordChangeViewModel
{
    [Required(ErrorMessage = "Enter the reference number of the approval.")]
    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the approval")]
    public override string? ApprovalReferenceNo { get; set; }

    [Required(ErrorMessage = "Enter the reason of the change.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason of the change")]
    public override string? Reason { get; set; }

    internal StudentDecisionRequest ToDecision() => new(Id, RowVersion, ApprovalReferenceNo!, Reason!);
}

/// <summary>Taking something away is never the filling of a gap, so it always needs the approval (FR-STU-16).</summary>
public sealed class HideDocumentViewModel : DecisionViewModel
{
    public int DocumentId { get; set; }

    /// <summary>Shown only.</summary>
    public string? Title { get; set; }
}

/// <summary>A new status (FR-STU-03).</summary>
public class StudentStatusViewModel : DecisionViewModel
{
    [Required(ErrorMessage = "Choose the status.")]
    [Display(Name = "Status")]
    public string Status { get; set; } = "";

    [Required(ErrorMessage = "Enter the day the status starts.")]
    [DataType(DataType.Date)]
    [Display(Name = "From")]
    public DateOnly? EffectiveDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Last day of the suspension")]
    public DateOnly? SuspendedUntil { get; set; }

    [Range(2000, 2100, ErrorMessage = "Enter a year, for example 2027.")]
    [Display(Name = "Expected back: year")]
    public int? ReturnYear { get; set; }

    [Range(1, 2, ErrorMessage = "Choose semester 1 or 2.")]
    [Display(Name = "Expected back: semester")]
    public int? ReturnSemester { get; set; }

    internal StudentStatusRequest ToRequest() => new(ToDecision(), Status, EffectiveDate!.Value, SuspendedUntil, ReturnYear, ReturnSemester);
}

public sealed class CorrectStudentStatusViewModel : StudentStatusViewModel
{
    public int EntryId { get; set; }

    internal static CorrectStudentStatusViewModel For(StatusEntryDto entry) => new()
    {
        EntryId = entry.Id, Status = entry.Status, EffectiveDate = entry.EffectiveDate, SuspendedUntil = entry.SuspendedUntil, ReturnYear = entry.ReturnYear,
        ReturnSemester = entry.ReturnSemester
    };
}

public sealed class TakeBackStatusViewModel : DecisionViewModel
{
    [Display(Name = "New section")]
    public int? SectionId { get; set; }

    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the Chairman's approval")]
    public string? SectionApprovalReferenceNo { get; set; }
}

/// <summary>A move to another section (FR-STU-06).</summary>
public sealed class ChangeSectionViewModel : DecisionViewModel
{
    [Required(ErrorMessage = "Choose the new section.")]
    [Display(Name = "New section")]
    public int? SectionId { get; set; }

    [Required(ErrorMessage = "Enter the first day in the new section.")]
    [DataType(DataType.Date)]
    [Display(Name = "From")]
    public DateOnly? StartDate { get; set; }
}

public sealed class CorrectSectionViewModel : DecisionViewModel
{
    [Required(ErrorMessage = "Choose the entry with the wrong date.")]
    [Display(Name = "Entry with the wrong date")]
    public int? EntryId { get; set; }

    [Required(ErrorMessage = "Enter the right date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Right date")]
    public DateOnly? StartDate { get; set; }
}
