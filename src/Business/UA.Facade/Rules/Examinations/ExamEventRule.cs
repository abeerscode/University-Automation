using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;

namespace UA.Facade.Rules.Examinations;

/// <summary>FR-EXM-01, BR-21, BR-29: an examination lies inside the published academic calendar.</summary>
public static class ExamEventRule
{
    public const string RuleId = "FR-EXM-01";

    /// <summary>"Semester final, July to December 2026".</summary>
    public static string NameOf(ExamEventType type, int calendarYear, int semesterNo) =>
        FormattableString.Invariant($"{(type == ExamEventType.SemesterFinal ? "Semester final" : "Special examination")}, {(semesterNo == 1 ? "January to June" : "July to December")} {calendarYear}");

    /// <summary>The window of the entry form and the days of the examination in the calendar.</summary>
    public static (CalendarEventType Form, CalendarEventType Days) DatesOf(ExamEventType type) => type == ExamEventType.SemesterFinal
        ? (CalendarEventType.ExamEntryForm, CalendarEventType.ExaminationPeriod)
        : (CalendarEventType.SpecialExamEntryForm, CalendarEventType.SpecialExamination);

    /// <param name="type">The examination.</param>
    /// <param name="isPublished">The calendar of the semester is published.</param>
    /// <param name="dates">The dates that this calendar has.</param>
    /// <param name="hasFinalSemester">A batch studies Year 4, Semester 2 in this semester.</param>
    /// <returns>The reason to refuse, or null.</returns>
    public static string? FindCreateProblem(ExamEventType type, bool isPublished, IReadOnlyCollection<CalendarEventType> dates, bool hasFinalSemester)
    {
        if (!isPublished)
            return "The academic calendar of this semester is not published, so the examination has no dates. The Registrar publishes the calendar first.";
        if (type == ExamEventType.Special && !hasFinalSemester)
            return "No batch is in its last semester here, and a special examination follows that result (BR-21). Choose the semester in which the batch finishes.";
        var (form, days) = DatesOf(type);
        return dates.Contains(form) && dates.Contains(days) ? null
            : "The academic calendar has no dates for this examination. The Registrar enters the entry form window and the days of the examination in the calendar first.";
    }
}
