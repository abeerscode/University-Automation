using UA.Facade.Rules.Academics;

namespace UA.Facade.Rules.Examinations;

/// <summary>The dates of the entry form of an examination, as the academic calendar has them (FR-ACA-05).</summary>
/// <param name="Late">With the late fine; null for a special examination, which has one window only.</param>
/// <param name="FeeDue">The last day to pay the examination fee; null when the calendar has none.</param>
/// <param name="Examination">The days of the examination.</param>
public sealed record EntryWindow(DayRange Open, DayRange? Late, DateOnly? FeeDue, DayRange Examination);

public enum EntryPhase
{
    /// <summary>Before the first day.</summary>
    Ahead,
    Open,

    /// <summary>Students submit with the late fine.</summary>
    Late,
    Closed
}

/// <summary>BR-33, BR-22, FR-EXM-04: when a student submits or changes the exam entry form, and who may.</summary>
public static class ExamEntryRule
{
    public const string RuleId = "BR-33";

    /// <summary>A day without work between the two windows belongs to the late one: the first has ended.</summary>
    public static EntryPhase PhaseOn(EntryWindow window, DateOnly today) =>
        today < window.Open.Start ? EntryPhase.Ahead
        : today <= window.Open.End ? EntryPhase.Open
        : today <= window.Late?.End ? EntryPhase.Late
        : EntryPhase.Closed;

    /// <summary>Returns the reason why the student cannot submit or change the form now, or null.</summary>
    /// <param name="phase">The window on this day.</param>
    /// <param name="isActive">FR-STU-04: nobody else enters for an examination.</param>
    /// <param name="isRegistered">The registration of the semester is confirmed (FR-ACA-09).</param>
    /// <param name="hasOnlyRetakesLeft">The batch has finished its eight semesters, or the examination is a special one: no registration is needed.</param>
    /// <param name="hasCourses">There is at least one course to enter for.</param>
    /// <param name="notSetUp">The registered courses that no committee examines yet.</param>
    public static string? FindProblem(EntryPhase phase, bool isActive, bool isRegistered, bool hasOnlyRetakesLeft, bool hasCourses, IReadOnlyCollection<string> notSetUp)
    {
        if (!isActive)
            return "Only an Active student enters for an examination. Ask the Registrar's office about your status.";
        if (phase == EntryPhase.Ahead)
            return "The exam entry form is not open yet. Come back on its first day.";
        if (phase == EntryPhase.Closed)
            return "The time for the exam entry form is over. Ask the office of the Controller of Examinations what to do.";
        if (!isRegistered && !hasOnlyRetakesLeft)
            return "You are not registered in this semester, so you cannot enter for its examinations. Ask the Registrar's office what to do.";
        if (notSetUp.Count > 0)
            return $"The examination of {string.Join(", ", notSetUp)} is not set up yet. Ask the office of your department, which names the examination committee.";
        return hasCourses ? null : "There is no course that you can enter for in this examination. Nothing needs to be done.";
    }

    /// <summary>BR-39, FR-FIN-14: a form submitted in the late window costs the late fine once, and so does a course that is added to it then. Taking a course off costs nothing.</summary>
    /// <param name="phase">The window on this day.</param>
    /// <param name="isNew">The form is submitted for the first time.</param>
    /// <param name="addsCourses">Courses are added to a form that was submitted before.</param>
    /// <param name="isLateAlready">The form has its late fine.</param>
    public static bool CostsLateFine(EntryPhase phase, bool isNew, bool addsCourses, bool isLateAlready) =>
        phase == EntryPhase.Late && !isLateAlready && (isNew || addsCourses);
}
