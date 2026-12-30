using System.Globalization;

namespace UA.Facade.Rules.Examinations;

/// <summary>One grade of a scale. The interval includes its lower bound and ends below the next higher one (BR-18).</summary>
public sealed record GradeLine(string Letter, decimal Point, decimal LowerBound);

/// <summary>BR-18, FR-EXM-26: what a grading scale must look like, and how the grade is read from it.</summary>
public static class GradingScaleRule
{
    public const string RuleId = "BR-18";
    public const string Fail = "F";
    public const string Pass = "D";

    /// <summary>The letters of the UGC scale, best first.</summary>
    public static IReadOnlyList<string> Letters { get; } = ["A+", "A", "A-", "B+", "B", "B-", "C+", "C", Pass, Fail];

    /// <summary>What is wrong with a scale, or null.</summary>
    public static string? FindProblem(IReadOnlyCollection<GradeLine> lines)
    {
        if (lines.FirstOrDefault(l => !Letters.Contains(l.Letter)) is { } unknown)
            return $"The grade {unknown.Letter} does not exist. Use {string.Join(", ", Letters)}.";
        if (lines.GroupBy(l => l.Letter).FirstOrDefault(g => g.Count() > 1) is { } twice)
            return $"The grade {twice.Key} is there twice. Keep one line.";
        if (lines.FirstOrDefault(l => l.Letter == Fail) is not { LowerBound: 0, Point: 0 })
            return "The grade F must start at 0 marks and give 0.00 points. Correct this line.";
        if (lines.All(l => l.Letter != Pass))
            return "The pass grade D is missing. Enter its marks and points.";
        foreach (var line in lines)
        {
            if (line.Point is < 0 or > 4)
                return $"The points of {line.Letter} must be from 0 to 4. Correct them.";
            if (line.LowerBound is < 0 or >= 100)
                return $"The marks of {line.Letter} must be from 0 to below 100. Correct them.";
            if (decimal.Round(line.Point, 2) != line.Point || decimal.Round(line.LowerBound, 2) != line.LowerBound)
                return $"The marks and points of {line.Letter} can have at most 2 decimals. Correct them.";
        }

        List<GradeLine> ordered = [.. lines.OrderBy(l => Letters.ToList().IndexOf(l.Letter))];
        foreach (var (better, worse) in ordered.Zip(ordered.Skip(1)))
        {
            if (better.LowerBound <= worse.LowerBound)
                return $"{better.Letter} must start at more marks than {worse.Letter}, which starts at {Show(worse.LowerBound)}. Correct one of the two.";
            if (better.Point <= worse.Point)
                return $"{better.Letter} must give more points than {worse.Letter}, which gives {worse.Point.ToString("0.00", CultureInfo.InvariantCulture)}. Correct one of the two.";
        }

        return null;
    }

    /// <summary>The grade of a stored total, read without rounding to a whole number.</summary>
    public static GradeLine GradeOf(decimal total, IEnumerable<GradeLine> lines) =>
        lines.Where(l => l.LowerBound <= total).MaxBy(l => l.LowerBound) ?? throw new ArgumentOutOfRangeException(nameof(total), total, "No grade starts at or below this total.");

    private static string Show(decimal marks) => marks.ToString("0.##", CultureInfo.InvariantCulture);
}
