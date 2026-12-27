using System.Globalization;

namespace UA.Facade.Rules.Academics;

/// <summary>The first and last roll of a section.</summary>
public sealed record RollRange(int From, int To);

/// <summary>BR-03: the sections of a batch, by roll ranges that do not overlap. BR-04: a roll has 3 digits.</summary>
public static class SectionRule
{
    public const string RuleId = "BR-03";
    public const int MaxRoll = 999;
    public const int MaxNameLength = 10;

    /// <summary>Whether a section can take the rolls placed in it. Returns the reason to refuse, or null.</summary>
    /// <param name="capacity">The size of the section.</param>
    /// <param name="rolls">The rolls placed in it at admission.</param>
    /// <param name="tolerance">How many students it may hold above its capacity.</param>
    public static string? FindProblem(int capacity, RollRange rolls, int tolerance)
    {
        if (rolls.To < rolls.From)
            return $"The last roll ({rolls.To}) is before the first roll ({rolls.From}). Correct the two rolls.";
        var students = rolls.To - rolls.From + 1;
        return students > capacity + tolerance
            ? $"Rolls {Show(rolls)} are {students} students, but a section of {capacity} holds at most {capacity + tolerance}. Correct the rolls or the capacity."
            : null;
    }

    public static bool Overlap(RollRange one, RollRange other) => one.From <= other.To && other.From <= one.To;

    /// <summary>The rolls from 1 to the seats that no section takes.</summary>
    public static IReadOnlyList<RollRange> FindGaps(IEnumerable<RollRange> sections, int seats)
    {
        var gaps = new List<RollRange>();
        var next = 1;
        foreach (var section in sections.OrderBy(s => s.From))
        {
            if (section.From > next)
                gaps.Add(new RollRange(next, Math.Min(section.From - 1, seats)));
            next = Math.Max(next, section.To + 1);
            if (next > seats)
                break;
        }
        if (next <= seats)
            gaps.Add(new RollRange(next, seats));
        return gaps;
    }

    public static string Show(RollRange rolls) => string.Create(CultureInfo.InvariantCulture, $"{rolls.From}–{rolls.To}");
}
