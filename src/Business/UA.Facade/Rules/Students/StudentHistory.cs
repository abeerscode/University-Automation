using UA.Entities.Students;
using UA.Facade.Rules.Common;

namespace UA.Facade.Rules.Students;

/// <summary>
/// BR-42: wrong rows of the histories stay. A correcting row takes the place of the row it replaces; the row in force is the
/// newest one that corrects none, or its correction (STU1).
/// </summary>
public static class StudentHistory
{
    /// <summary>Null for a student without rows.</summary>
    public static StudentStatusHistory? StatusInForce(IReadOnlyCollection<StudentStatusHistory> rows) => Standing(rows) is [.., var last] ? last : null;

    public static StudentPlacement? PlacementInForce(IReadOnlyCollection<StudentPlacement> rows) => Standing(rows) is [.., var last] ? last : null;

    /// <summary>The rows that count, oldest first, each with its last correction in its place.</summary>
    public static IReadOnlyList<StudentStatusHistory> Standing(IReadOnlyCollection<StudentStatusHistory> rows) => Standing(rows, row => row.Id, row => row.CorrectsId);

    public static IReadOnlyList<StudentPlacement> Standing(IReadOnlyCollection<StudentPlacement> rows) => Standing(rows, row => row.Id, row => row.CorrectsId);

    /// <summary>
    /// Another date for a row of a history: it stays between the rows before and after, so that their order never changes. Returns
    /// the reason to refuse, or null.
    /// </summary>
    /// <param name="date">The right date.</param>
    /// <param name="before">The date of the row before, or the first possible day.</param>
    /// <param name="after">The date of the row after; null for the newest.</param>
    /// <param name="today">The date in Dhaka.</param>
    public static string? FindDateProblem(DateOnly date, DateOnly before, DateOnly? after, DateOnly today)
    {
        if (date > today)
            return "The date is in the future. Enter today or an earlier day.";
        if (date < before)
            return $"The date is too early. Choose {DateText.Show(before)} or a later day.";
        return date > after ? $"The next entry starts on {DateText.Show(after.Value)}. Choose that day or an earlier one." : null;
    }

    private static List<T> Standing<T>(IReadOnlyCollection<T> rows, Func<T, int> id, Func<T, int?> corrects)
        where T : class
    {
        var corrections = rows.Where(r => corrects(r) is not null).ToDictionary(r => corrects(r)!.Value);
        return [.. rows.Where(r => corrects(r) is null).OrderBy(id).Select(LastOf)];

        T LastOf(T row)
        {
            while (corrections.TryGetValue(id(row), out var correction))
                row = correction;
            return row;
        }
    }
}
