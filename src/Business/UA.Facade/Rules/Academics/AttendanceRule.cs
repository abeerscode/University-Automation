using UA.Entities.Academics.Enums;

namespace UA.Facade.Rules.Academics;

/// <summary>The classes of one student in one course.</summary>
/// <param name="Counted">Held for the student, without the excused ones.</param>
/// <param name="Attended">Present or late.</param>
public sealed record AttendanceTally(int Counted, int Attended, int Excused)
{
    /// <summary>With 2 decimals, half up; null when no class counted.</summary>
    public decimal? Percent => Counted == 0 ? null : AttendanceRule.Round(100m * Attended / Counted);
}

/// <summary>One band of the scale: from this percentage on, these marks.</summary>
public sealed record AttendanceBand(decimal LowerBound, decimal Marks);

/// <summary>BR-10, BR-11 and BR-12: what counts, the standing and the marks.</summary>
public static class AttendanceRule
{
    public const string RuleId = "BR-10";
    public const string StandingRuleId = "BR-11";
    public const string ScaleRuleId = "BR-12";

    /// <summary>FR-ACA-12: the teacher may change a class until the end of the third day after the first save.</summary>
    public const int DaysToChange = 3;

    /// <summary>BR-10: late counts as present. An absence on an excused day is left out; a student who came on such a day counts.</summary>
    /// <param name="records">Of the classes that were held.</param>
    public static AttendanceTally Tally(IEnumerable<(DateOnly Date, AttendanceStatus Status)> records, IReadOnlyCollection<DayRange> excusedDays)
    {
        var (counted, attended, excused) = (0, 0, 0);
        foreach (var (date, status) in records)
        {
            if (status == AttendanceStatus.Absent && excusedDays.Any(d => d.Contains(date)))
            {
                excused++;
                continue;
            }

            counted++;
            if (status != AttendanceStatus.Absent)
                attended++;
        }

        return new AttendanceTally(counted, attended, excused);
    }

    /// <summary>BR-11 (Q-77): the plain mean of the course percentages. A course without a counted class is left out; null when there is none at all.</summary>
    public static decimal? Average(IEnumerable<decimal?> percents)
    {
        var counted = percents.OfType<decimal>().ToList();
        return counted.Count == 0 ? null : Round(counted.Average());
    }

    /// <summary>BR-11, read from the average as it is stored, so 74.996 is 75.00 and collegiate.</summary>
    public static AttendanceStandingType StandingOf(decimal? average, decimal collegiate, decimal disCollegiate) =>
        average is not { } value ? AttendanceStandingType.NotApplicable
        : value >= collegiate ? AttendanceStandingType.Collegiate
        : value >= disCollegiate ? AttendanceStandingType.NonCollegiate
        : AttendanceStandingType.DisCollegiate;

    /// <summary>BR-12: the marks of the highest band that the percentage reaches.</summary>
    public static decimal? MarksOf(decimal? percent, IEnumerable<AttendanceBand> bands) =>
        percent is not { } value ? null : bands.Where(b => b.LowerBound <= value).MaxBy(b => b.LowerBound)?.Marks ?? 0;

    /// <summary>The last day on which the teacher may change the class.</summary>
    public static DateOnly ChangeableUntil(DateTimeOffset recordedAt) => DateOnly.FromDateTime(recordedAt.DateTime).AddDays(DaysToChange);

    /// <summary>The bands of BR-12: the reason why they cannot be used, or null.</summary>
    public static string? FindScaleProblem(decimal maximum, IReadOnlyCollection<AttendanceBand> bands)
    {
        var ordered = bands.OrderBy(b => b.LowerBound).ToList();
        if (maximum is <= 0 or > 100)
            return "The highest marks must be more than 0 and at most 100. Correct them.";
        if (ordered.Count == 0 || ordered[0].LowerBound != 0)
            return "No band starts at 0%. Add one, so that every percentage has marks.";
        if (ordered.Exists(b => b.LowerBound is < 0 or > 100))
            return "A band starts below 0% or above 100%. Correct it.";
        if (ordered.Exists(b => b.Marks < 0 || b.Marks > maximum))
            return $"The marks of a band must lie between 0 and {maximum:0.##}. Correct them.";
        if (ordered.Select(b => b.LowerBound).Distinct().Count() < ordered.Count)
            return "Two bands start at the same percentage. Remove one.";
        return ordered.Zip(ordered.Skip(1)).Any(p => p.Second.Marks < p.First.Marks) ? "A higher percentage gets fewer marks than a lower one. Correct the marks." : null;
    }

    /// <summary>BR-10, open point 7 of ACA2: the approved days of a semester, without an overlap and up to the limit. The reason to refuse, or null.</summary>
    /// <param name="approved">The days that are approved already.</param>
    /// <param name="weeks">The limit of the semester.</param>
    public static string? FindExcuseProblem(DayRange days, IReadOnlyCollection<DayRange> approved, DayRange semester, int weeks)
    {
        if (days.End < days.Start)
            return "The last day is before the first day. Correct the dates.";
        if (!semester.Contains(days.Start) || !semester.Contains(days.End))
            return "The days lie outside the semester. Correct the dates.";
        if (approved.Any(a => a.Start <= days.End && days.Start <= a.End))
            return "Some of these days are excused already. Choose only the days that are missing.";
        var (limit, used, asked) = (weeks * 7, approved.Sum(Length), Length(days));
        return used + asked > limit
            ? $"At most {limit} days can be excused in a semester. {(used == 0 ? "These" : $"{used} are excused already, and these")} are {asked}. Choose fewer days."
            : null;
    }

    internal static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private static int Length(DayRange days) => days.End.DayNumber - days.Start.DayNumber + 1;
}
