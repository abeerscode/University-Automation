namespace UA.Facade.Rules.Students;

/// <summary>Section 11.2: the blood groups that a student record may hold.</summary>
public static class BloodGroups
{
    public static IReadOnlyList<string> All { get; } = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];

    /// <summary>Returns the reason to refuse, or null.</summary>
    public static string? FindProblem(string group) =>
        All.Contains(group) ? null : $"This is no blood group. Use one of these: {string.Join(", ", All)}.";
}
