using System.Globalization;
using UA.Facade.DTO.Common;
using UA.Framework.Exceptions;

namespace UA.Facade.Rules.Administration;

/// <summary>One column of an import file.</summary>
/// <param name="Heading">As it must stand in the file; capitals and extra spaces do not matter.</param>
/// <param name="Help">What to enter.</param>
/// <param name="Example">A value as in the file.</param>
/// <param name="IsRequired">Whether the file must have the column and each row a value in it.</param>
public sealed record ImportColumn(string Heading, string Help, string Example, bool IsRequired = true);

/// <summary>One line of the error report (SR-18).</summary>
public sealed record ImportProblem(int RowNo, string? Column, string? Value, string Message);

/// <summary>SR-18: finds the headings of an import file and gives its rows by column, so that every import reports errors alike.</summary>
public static class ImportTable
{
    public const string RuleId = "SR-18";

    /// <summary>The template has a title and notes above the headings.</summary>
    internal const int HeadingRows = 20;

    /// <exception cref="BusinessRuleException">The file has other columns, or no row.</exception>
    public static IReadOnlyList<ImportRow> Read(IReadOnlyList<ImportFileRow> file, IReadOnlyList<ImportColumn> columns, int maxRows)
    {
        var byName = columns.ToDictionary(c => Normalize(c.Heading), StringComparer.OrdinalIgnoreCase);
        var heading = file.Take(HeadingRows).FirstOrDefault(row => row.Cells.Count(c => byName.ContainsKey(Normalize(c))) * 2 >= columns.Count)
            ?? throw Refuse($"The file has no row with the headings. It needs these columns: {string.Join(", ", columns.Select(c => c.Heading))}. Start from the template.");

        var names = heading.Cells.Select(Normalize).ToList();
        if (columns.Where(c => c.IsRequired && !names.Contains(Normalize(c.Heading), StringComparer.OrdinalIgnoreCase)).Select(c => c.Heading).ToList() is { Count: > 0 } missing)
            throw Refuse($"The file has no column {string.Join(", ", missing)}. Add it, or start from the template.");
        // A misspelled heading of an optional column would otherwise lose its values without a word.
        if (names.Where(n => n.Length > 0 && !byName.ContainsKey(n)).ToList() is { Count: > 0 } unknown)
            throw Refuse($"The import does not know the column {string.Join(", ", unknown)}. Correct the heading, or remove the column.");
        if (names.Where(n => n.Length > 0).GroupBy(n => n, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } twice)
            throw Refuse($"The column {twice.Key} is there twice. Keep one of them.");

        var rows = new List<ImportRow>();
        foreach (var row in file.Where(r => r.RowNo > heading.RowNo))
        {
            if (row.Cells.Select((value, index) => (value, index)).Any(c => c.value.Length > 0 && (c.index >= names.Count || names[c.index].Length == 0)))
                throw Refuse($"Row {row.RowNo} has a value in a column without a heading. Remove it, or start from the template.");
            rows.Add(new ImportRow(row.RowNo, names.Select((name, index) => (name, value: index < row.Cells.Count ? row.Cells[index] : ""))
                .Where(c => c.name.Length > 0).ToDictionary(c => byName[c.name].Heading, c => c.value), columns));
        }
        if (rows.Count > maxRows)
            throw Refuse($"The file has more than {maxRows.ToString("#,##0", CultureInfo.InvariantCulture)} rows. Split it, and import the parts one after the other.");
        return rows.Count > 0 ? rows : throw Refuse("The file has headings but no rows. Fill in one row for each record.");
    }

    private static string Normalize(string heading) => string.Join(' ', heading.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static BusinessRuleException Refuse(string message) => new(RuleId, message);
}

/// <summary>A row of the file. Reading a wrong value adds a problem and gives null.</summary>
public sealed class ImportRow(int rowNo, IReadOnlyDictionary<string, string> values, IReadOnlyList<ImportColumn> columns)
{
    private readonly List<ImportProblem> _problems = [];

    public int RowNo { get; } = rowNo;

    public IReadOnlyList<ImportProblem> Problems => _problems;

    /// <summary>The text of the column; null when it is empty.</summary>
    public string? Text(string column)
    {
        if (values.GetValueOrDefault(column, "") is { Length: > 0 } value)
            return value;
        if (columns.Single(c => c.Heading == column).IsRequired)
            Refuse(column, "This value is missing. Enter it.");
        return null;
    }

    public int? Whole(string column, int min, int max)
    {
        if (Text(column) is not { } text)
            return null;
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= min && number <= max)
            return number;
        Refuse(column, $"This must be a whole number from {min} to {max}, in the digits 0 to 9. Correct it.");
        return null;
    }

    public decimal? Number(string column)
    {
        if (Text(column) is not { } text)
            return null;
        if (decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
            return number;
        Refuse(column, "This must be a number in the digits 0 to 9, with a point before the decimals. Correct it.");
        return null;
    }

    /// <summary>A real date cell of Excel arrives in the same form.</summary>
    public DateOnly? Date(string column)
    {
        if (Text(column) is not { } text)
            return null;
        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;
        Refuse(column, "This must be a date as year-month-day, for example 2005-03-14. Correct it.");
        return null;
    }

    /// <summary>One of the values of a list; capitals and spaces do not matter.</summary>
    public T? OneOf<T>(string column)
        where T : struct, Enum
    {
        if (Text(column) is not { } text)
            return null;
        if (Enum.GetNames<T>().FirstOrDefault(n => string.Equals(n, text.Replace(" ", ""), StringComparison.OrdinalIgnoreCase)) is { } name)
            return Enum.Parse<T>(name);
        Refuse(column, $"This must be one of these: {string.Join(", ", Enum.GetNames<T>())}. Correct it.");
        return null;
    }

    public void Refuse(string column, string message) =>
        _problems.Add(new ImportProblem(RowNo, column, values.GetValueOrDefault(column), message));

    /// <summary>For the result of a rule, where null means that nothing is wrong.</summary>
    /// <returns>Whether the value may stay.</returns>
    public bool Check(string column, string? problem)
    {
        if (problem is not null)
            Refuse(column, problem);
        return problem is null;
    }
}
