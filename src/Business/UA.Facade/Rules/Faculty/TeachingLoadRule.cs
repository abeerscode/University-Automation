namespace UA.Facade.Rules.Faculty;

/// <summary>FR-FAC-11 (Q-48): how the credits of an offering count for its teachers.</summary>
public static class TeachingLoadRule
{
    /// <summary>The credits are divided equally among the teachers, and a course over two semesters counts half in each.</summary>
    /// <param name="credits">Of the course.</param>
    /// <param name="durationSemesters">1, or 2 for a project or thesis.</param>
    /// <param name="teachers">How many teach the offering at the end of the semester.</param>
    public static decimal Share(decimal credits, int durationSemesters, int teachers) =>
        Math.Round(credits / durationSemesters / teachers, 2, MidpointRounding.AwayFromZero);

    /// <summary>Whether an assignment counts: it runs at the end of the semester, or still runs when the semester has not ended.</summary>
    /// <param name="assignedAt">When it began.</param>
    /// <param name="endedAt">When it ended; null while it runs.</param>
    /// <param name="semesterEnd">The last day of the semester.</param>
    public static bool Counts(DateTimeOffset assignedAt, DateTimeOffset? endedAt, DateOnly semesterEnd) =>
        DateOnly.FromDateTime(assignedAt.DateTime) <= semesterEnd && (endedAt is null || DateOnly.FromDateTime(endedAt.Value.DateTime) > semesterEnd);
}
