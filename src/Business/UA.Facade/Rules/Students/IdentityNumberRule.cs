namespace UA.Facade.Rules.Students;

/// <summary>Section 11.2: the NID or birth registration number of a student. Bangladesh issues them with 10 to 17 digits.</summary>
public static class IdentityNumberRule
{
    public const string RuleId = "FR-STU-01";

    /// <summary>Returns the reason to refuse, or null. The message never repeats the number (NFR-PRV-02).</summary>
    /// <param name="number">Without spaces.</param>
    public static string? FindProblem(string number) =>
        number.Length is >= 10 and <= 17 && number.All(char.IsAsciiDigit)
            ? null
            : "The number must have 10 to 17 digits, without letters or signs. Check it on the card or certificate.";
}
