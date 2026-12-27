using System.Text.RegularExpressions;

namespace UA.Facade.Rules.Academics;

/// <summary>FR-ACA-02, BR-05: the code, title and credits of one course of a curriculum. Each method returns the reason to refuse, or null.</summary>
public static partial class CurriculumLineRule
{
    public const int MaxCodeLength = 20;
    public const int MaxTitleLength = 200;

    private const decimal MaxCredits = 999.9m;

    /// <summary>Course codes are compared with single spaces, as "CSE 1101".</summary>
    public static string NormalizeCode(string code) => Spaces().Replace(code.Trim(), " ");

    public static string? FindCodeProblem(string code) =>
        code.Length is 0 or > MaxCodeLength
            ? $"The course code must have 1 to {MaxCodeLength} characters. Enter it as the curriculum prints it, for example CSE 1101."
            : null;

    public static string? FindTitleProblem(string title) =>
        title.Length is 0 or > MaxTitleLength
            ? $"The course title must have 1 to {MaxTitleLength} characters. Enter it as the curriculum prints it."
            : null;

    /// <summary>BR-06.</summary>
    public static string? FindCreditsProblem(decimal credits) =>
        credits is <= 0 or > MaxCredits || decimal.Round(credits, 1) != credits
            ? "The credits must be more than 0, with at most one decimal place, for example 3 or 1.5. Enter the credits of the course."
            : null;

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
