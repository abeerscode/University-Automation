using UA.Entities.Students;

namespace UA.Facade.Rules.Students;

/// <summary>
/// BR-42: wrong rows of the histories stay. A correcting row takes the place of the row it replaces; the row in force is the
/// newest one that corrects none, or its correction (STU1).
/// </summary>
public static class StudentHistory
{
    /// <summary>Null for a student without rows.</summary>
    public static StudentStatusHistory? StatusInForce(IReadOnlyCollection<StudentStatusHistory> rows) =>
        InForce(rows, row => row.Id, row => row.CorrectsId);

    public static StudentPlacement? PlacementInForce(IReadOnlyCollection<StudentPlacement> rows) =>
        InForce(rows, row => row.Id, row => row.CorrectsId);

    private static T? InForce<T>(IReadOnlyCollection<T> rows, Func<T, int> id, Func<T, int?> corrects)
        where T : class
    {
        var row = rows.Where(r => corrects(r) is null).MaxBy(id);
        while (row is not null && rows.FirstOrDefault(r => corrects(r) == id(row)) is { } correction)
            row = correction;
        return row;
    }
}
