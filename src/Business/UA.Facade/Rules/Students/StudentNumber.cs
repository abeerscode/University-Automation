using System.Globalization;

namespace UA.Facade.Rules.Students;

/// <summary>
/// BR-04: the parts of a student ID: admission year (2 digits), intake (1 = January), department code (2) and roll (3), for
/// example 25101001. The ID never changes (FR-STU-02).
/// </summary>
public sealed record StudentNumber(int AdmissionYear, int IntakeNo, string DepartmentIdCode, int Roll)
{
    public const string RuleId = "BR-04";
    public const int Length = 8;

    /// <summary>Returns null when the text is no student ID.</summary>
    public static StudentNumber? Parse(string? text) =>
        text is { Length: Length } && text.All(char.IsAsciiDigit) && Number(text[5..]) is > 0 and var roll
            ? new StudentNumber(2000 + Number(text[..2]), text[2] - '0', text[3..5], roll)
            : null;

    private static int Number(string digits) => int.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
}
