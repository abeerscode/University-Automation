namespace UA.Facade.Rules.Academics;

/// <summary>FR-ACA-07: the courses of a semester follow from the year and semester that the batch studies then (BR-02, BR-05).</summary>
public static class OfferingRule
{
    public const string RuleId = "FR-ACA-07";

    /// <summary>Whether a course of the curriculum is taught in a semester. One over two semesters is taught in both (FR-EXM-17).</summary>
    public static bool IsTaught(int yearNo, int semesterNo, int durationSemesters, YearSemester at)
    {
        var offset = CurriculumPlacement.Index(at.YearNo, at.SemesterNo) - CurriculumPlacement.Index(yearNo, semesterNo);
        return offset >= 0 && offset < durationSemesters;
    }

    /// <summary>The offerings of a semester that is over are history (BR-42). Returns the reason to refuse a change, or null.</summary>
    public static string? FindEndedProblem(DateOnly semesterEnd, DateOnly today) =>
        today > semesterEnd
            ? "This semester is over, and its offerings are part of the academic history. Choose the present semester or a later one."
            : null;
}
