using UA.Entities.Academics.Enums;

namespace UA.Facade.Rules.Academics;

/// <summary>
/// FR-ACA-03: a curriculum version has program educational objectives (PEO1, PEO2 ...) and program outcomes (PO1, PO2 ...);
/// each of its courses has course outcomes (CO1, CO2 ...), mapped to program outcomes with a strength from 1 to 3.
/// </summary>
public static class OutcomeRule
{
    public const string RuleId = "FR-ACA-03";
    public const int MinStrength = 1;
    public const int MaxStrength = 3;

    /// <summary>
    /// Outcomes are written in a draft and also after the approval, because they may be written later than the courses (ACA1).
    /// Returns the reason to refuse a change, or null.
    /// </summary>
    public static string? FindVersionProblem(CurriculumStatus status) => status == CurriculumStatus.Withdrawn
        ? "This curriculum version is withdrawn, so its objectives and outcomes no longer change. Open a draft or an approved version."
        : null;

    /// <summary>Only a draft is no history yet, so only its lines are removed; later they are switched off (BR-42).</summary>
    public static bool IsRemovedForGood(CurriculumStatus status) => status == CurriculumStatus.Draft;

    /// <summary>A number is used once, also by a line that is switched off. Returns the reason to refuse, or null.</summary>
    /// <param name="prefix">PEO, PO or CO.</param>
    /// <param name="usedNumbers">The numbers of the other lines of the same version or course.</param>
    public static string? FindNumberProblem(string prefix, int number, IEnumerable<int> usedNumbers)
    {
        if (number is < 1 or > byte.MaxValue)
            return $"The number must be from 1 to {byte.MaxValue}. Enter 1 for {prefix}1, 2 for {prefix}2 and so on.";
        return usedNumbers.Contains(number)
            ? $"{prefix}{number} exists already, perhaps switched off. Change that one, or use another number."
            : null;
    }

    /// <summary>The number to propose for a new line.</summary>
    public static int NextNumber(IEnumerable<int> usedNumbers) => usedNumbers.DefaultIfEmpty().Max() + 1;

    /// <summary>Returns the reason to refuse a strength, or null.</summary>
    public static string? FindStrengthProblem(int strength) => strength is < MinStrength or > MaxStrength
        ? $"The strength of a mapping must be from {MinStrength} to {MaxStrength}. Choose one from the list, or \"Not mapped\"."
        : null;
}
