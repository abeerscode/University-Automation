using UA.Facade.Rules.Academics;

namespace UA.Facade.Rules.Students;

/// <summary>
/// FR-STU-17, BR-02: the year and semester of an active student follow from the present batch, so the filter of the list is a
/// filter on the batch (STU1). It is written as "3-1".
/// </summary>
public static class StudentSemester
{
    public static IReadOnlyList<string> All { get; } = [.. from year in Enumerable.Range(1, 4) from semester in Enumerable.Range(1, 2) select $"{year}-{semester}"];

    /// <summary>Null before the first and after the last semester of the batch.</summary>
    public static string? Of(int batchYear, DateOnly today) =>
        BatchRule.SemesterOf(batchYear, today) is { } semester ? $"{semester.YearNo}-{semester.SemesterNo}" : null;

    /// <summary>The admission year of the batch that studies in this semester today; null when no batch does.</summary>
    public static int? BatchYearFor(string semester, DateOnly today) =>
        Enumerable.Range(today.Year - 4, 5).Cast<int?>().FirstOrDefault(year => Of(year!.Value, today) == semester);
}
