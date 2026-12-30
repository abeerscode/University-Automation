using UA.Entities.Academics.Enums;
using UA.Entities.Finance;
using UA.Facade.Rules.Academics;

namespace UA.Facade.Rules.Finance;

/// <summary>BR-37, FR-FIN-01, FR-FIN-02: which amount a student pays, and when a rate may change.</summary>
public static class FeeRateRule
{
    public const string RuleId = "BR-37";

    /// <summary>
    /// The rates of a student: of the rows that have taken effect, those for the latest first batch not after the student's own, and of
    /// these the latest date. For the examination fee that can be several rows, one per type of course.
    /// </summary>
    /// <param name="rates">The rows of one fee and one department.</param>
    /// <param name="admissionYear">Of the present batch, so a readmitted student pays the rates of the new batch.</param>
    /// <param name="day">The day the due belongs to: the first day of the semester, or today for a request.</param>
    public static IReadOnlyList<FeeRate> InEffect(IEnumerable<FeeRate> rates, int admissionYear, DateOnly day)
    {
        var usable = rates.Where(r => r.IsCurrent && r.FromAdmissionYear <= admissionYear && r.EffectiveFrom <= day).ToList();
        if (usable.Count == 0)
            return [];
        var year = usable.Max(r => r.FromAdmissionYear);
        var date = usable.Where(r => r.FromAdmissionYear == year).Max(r => r.EffectiveFrom);
        return [.. usable.Where(r => r.FromAdmissionYear == year && r.EffectiveFrom == date).OrderBy(r => r.CourseType)];
    }

    /// <summary>SR-03: a rate applies from a semester that has not started; only a provisional rate may be replaced for the running one.</summary>
    /// <param name="effectiveFrom">The first day of the semester from which the new rate applies.</param>
    /// <param name="today">The date in Dhaka.</param>
    /// <param name="replacesProvisional">The rate that holds until then is a provisional one.</param>
    public static string? FindStartProblem(DateOnly effectiveFrom, DateOnly today, bool replacesProvisional)
    {
        var running = AcademicCalendarRule.Semester(today.Year, today.Month <= 6 ? 1 : 2).Start;
        if (effectiveFrom > running || (effectiveFrom == running && replacesProvisional))
            return null;
        return "A new amount applies from a semester that has not started, because the dues of the running one exist already. Choose a later semester.";
    }

    /// <summary>One amount for the whole examination fee and amounts per type of course cannot start on the same day.</summary>
    /// <param name="sameStart">The current rows of the same fee, department, first batch and date.</param>
    /// <param name="courseType">Of the new row; null for one amount.</param>
    public static string? FindMixProblem(IEnumerable<FeeRate> sameStart, CourseType? courseType) =>
        sameStart.Any(r => (r.CourseType is null) != (courseType is null))
            ? "This semester has an amount of the other kind already: either one amount for all courses, or one per type of course. Choose the same kind."
            : null;
}
