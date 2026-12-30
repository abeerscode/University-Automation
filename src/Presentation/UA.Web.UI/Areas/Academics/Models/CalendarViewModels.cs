using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>The words for the dates of the calendar (FR-ACA-05).</summary>
public static class CalendarText
{
    public static string Semester(int year, int semesterNo) => $"{year}, Semester {semesterNo}";

    public static string Label(string type) => type switch
    {
        "Teaching" => "Teaching",
        "Registration" => "Registration",
        "LateRegistration" => "Late registration",
        "LastRegistrationDay" => "Last registration day",
        "AttendanceLock" => "Attendance lock",
        "ExamEntryForm" => "Exam entry form",
        "LateExamEntryForm" => "Late exam entry form",
        "PreparatoryLeave" => "Preparatory leave",
        "ExaminationPeriod" => "Examination period",
        "MakeUpDays" => "Make-up days",
        "ResultDue" => "Results due",
        "SemesterFeeDue" => "Semester fee due",
        "ExaminationFeeDue" => "Examination fee due",
        "SpecialExamEntryForm" => "Entry form of the special examination (optional)",
        "SpecialExamination" => "Special examination (optional)",
        _ => type
    };

    public static string Help(string type) => type switch
    {
        "Teaching" => "The first and the last day with classes. The registration days are counted from the first one (BR-09). BR-06 counts 14 teaching weeks.",
        "SemesterFeeDue" => "The last day to pay the semester fee.",
        "AttendanceLock" => "The day the attendance is fixed: from the end of teaching, before the examinations.",
        "ExamEntryForm" => "When students submit the exam entry form, before the examinations.",
        "LateExamEntryForm" => "After the window above, still before the examinations.",
        "ExaminationFeeDue" => "Not before the exam entry form opens.",
        "PreparatoryLeave" => "Between the end of teaching and the examinations.",
        "ExaminationPeriod" => "The semester-final examinations.",
        "MakeUpDays" => "After the examinations, for papers that clash (BR-34). Weekends and holidays do not count.",
        "SpecialExamEntryForm" => "Only when a batch finishes in this semester and a special examination is held (BR-21). It may lie in the next semester.",
        "SpecialExamination" => "The days of that examination, within 3 months of the result. They may lie in the next semester.",
        "ResultDue" => "The last day to submit the results. It may lie in the next semester (BR-32).",
        _ => ""
    };
}

public sealed class CreateCalendarViewModel
{
    [Required(ErrorMessage = "Enter the year, for example 2027.")]
    [Range(2000, 2100, ErrorMessage = "Enter a year from {1} to {2}.")]
    [Display(Name = "Year")]
    public int? CalendarYear { get; set; }

    [Required(ErrorMessage = "Choose the semester.")]
    [Display(Name = "Semester")]
    public int? SemesterNo { get; set; }
}

/// <summary>The dates that the Registrar sets, all on one form, because they must follow each other.</summary>
public sealed class CalendarDatesViewModel
{
    public int CalendarId { get; set; }

    public string RowVersion { get; set; } = "";

    public List<CalendarDateRow> Dates { get; set; } = [];

    [BindNever]
    public AcademicCalendarDto? Calendar { get; set; }
}

public sealed class CalendarDateRow
{
    public string Type { get; set; } = "";

    [DataType(DataType.Date)]
    public DateOnly? Start { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? End { get; set; }
}

/// <summary>A holiday: added or changed.</summary>
public sealed class HolidayViewModel
{
    public int CalendarId { get; set; }

    /// <summary>Null for a new holiday.</summary>
    public int? HolidayId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the name of the holiday.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Holiday")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Enter the first day.")]
    [DataType(DataType.Date)]
    [Display(Name = "First day")]
    public DateOnly? Start { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Last day")]
    public DateOnly? End { get; set; }

    [BindNever]
    public AcademicCalendarDto? Calendar { get; set; }
}

public sealed class CallOffHolidayViewModel
{
    public int CalendarId { get; set; }

    public string RowVersion { get; set; } = "";

    public int HolidayId { get; set; }

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public AcademicCalendarDto? Calendar { get; set; }
}

public sealed class PublishCalendarViewModel
{
    public int CalendarId { get; set; }

    public string RowVersion { get; set; } = "";

    [BindNever]
    public AcademicCalendarDto? Calendar { get; set; }
}
