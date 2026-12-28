namespace UA.Facade.Rules.Students;

/// <summary>One value of the student record before and after a change; null when it is empty.</summary>
/// <param name="IsRequired">Section 11.2 calls the value mandatory, so it cannot be emptied again.</param>
/// <param name="IsEmergencyContact">The emergency contact is not on the application form (STU1, open point 4).</param>
public sealed record RecordValue(string Name, string? Old, string? New, bool IsRequired = false, bool IsEmergencyContact = false)
{
    public bool IsChanged => Old != New;
}

/// <summary>FR-STU-16, BR-41: a change by the registry needs a paper approval.</summary>
public static class StudentRecordRule
{
    public const string RuleId = "FR-STU-16";

    /// <summary>
    /// Filling an empty value of a migrated student, and entering the emergency contact for the first time, change nothing that
    /// was approved, so they need no approval (STU1, open point 5).
    /// </summary>
    public static bool NeedsApproval(IEnumerable<RecordValue> values, bool isMigrated) =>
        values.Any(v => v.IsChanged && !(v.Old is null && (isMigrated || v.IsEmergencyContact)));

    /// <summary>Returns the reason to refuse, or null.</summary>
    public static string? FindEmptiedProblem(IEnumerable<RecordValue> values) =>
        values.FirstOrDefault(v => v.IsRequired && v.Old is not null && v.New is null) is { } emptied
            ? $"The {emptied.Name} cannot be removed: every student record needs it. Enter the right value."
            : null;
}
