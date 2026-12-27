using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;

namespace UA.Facade.Rules.Faculty;

/// <summary>
/// FR-FAC-04, FR-FAC-09, BR-42: the status of a faculty or staff member follows from a history that is never changed. A wrong
/// status is put right with a new row, a wrong date with a row that takes the place of the wrong one.
/// </summary>
public static class EmployeeStatusRule
{
    public const string RuleId = "FR-FAC-09";

    /// <summary>The rows that count, oldest first: those that no other row corrects. On the same date the later entry wins.</summary>
    public static IReadOnlyList<EmployeeStatusHistory> Standing(IReadOnlyCollection<EmployeeStatusHistory> rows)
    {
        var corrected = rows.Where(r => r.CorrectsId is not null).Select(r => r.CorrectsId!.Value).ToHashSet();
        return [.. rows.Where(r => !corrected.Contains(r.Id)).OrderBy(r => r.EffectiveDate).ThenBy(r => r.Id)];
    }

    /// <summary>A new status. Returns the reason to refuse, or null.</summary>
    /// <param name="rows">The whole history of the person.</param>
    /// <param name="newStatus">The status from the effective date on.</param>
    /// <param name="effectiveDate">Today or earlier.</param>
    /// <param name="reason">Required: only the first row, made with the profile, has none.</param>
    /// <param name="today">The date in Dhaka.</param>
    public static string? FindChangeProblem(
        IReadOnlyCollection<EmployeeStatusHistory> rows, EmployeeStatus newStatus, DateOnly effectiveDate, string? reason, DateOnly today)
    {
        var current = Standing(rows)[^1];
        if (current.NewStatus == newStatus)
            return "The person has this status already. Choose another status, or correct the date of the last change.";
        if (string.IsNullOrWhiteSpace(reason))
            return "The reason is missing. Enter why the status changes.";
        if (effectiveDate > today)
            return "The date is in the future. Enter the change on the day it starts.";
        return effectiveDate < current.EffectiveDate
            ? $"The present status started on {Show(current.EffectiveDate)}. Choose that day or a later one."
            : null;
    }

    /// <summary>Another date for a row of the history. Returns the reason to refuse, or null.</summary>
    /// <param name="rows">The whole history of the person.</param>
    /// <param name="wrong">The row with the wrong date.</param>
    /// <param name="effectiveDate">The right date, between the rows before and after.</param>
    /// <param name="reason">Required.</param>
    /// <param name="today">The date in Dhaka.</param>
    public static string? FindCorrectionProblem(
        IReadOnlyCollection<EmployeeStatusHistory> rows, EmployeeStatusHistory wrong, DateOnly effectiveDate, string? reason, DateOnly today)
    {
        var standing = Standing(rows).ToList();
        var position = standing.IndexOf(wrong);
        if (position < 0)
            return "This entry has been corrected already. Correct the entry that replaced it.";
        if (string.IsNullOrWhiteSpace(reason))
            return "The reason is missing. Enter what was wrong.";
        if (effectiveDate == wrong.EffectiveDate)
            return "This is the date of the entry already. Enter the right date.";
        if (effectiveDate > today)
            return "The date is in the future. Enter today or an earlier day.";

        // The correcting row has a higher ID than its neighbours, so on the date of the next row it would count after it.
        if (position > 0 && effectiveDate < standing[position - 1].EffectiveDate)
            return $"The status before this one started on {Show(standing[position - 1].EffectiveDate)}. Choose that day or a later one.";
        return position < standing.Count - 1 && effectiveDate >= standing[position + 1].EffectiveDate
            ? $"The next status started on {Show(standing[position + 1].EffectiveDate)}. Choose an earlier day."
            : null;
    }

    private static string Show(DateOnly date) => date.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
}
