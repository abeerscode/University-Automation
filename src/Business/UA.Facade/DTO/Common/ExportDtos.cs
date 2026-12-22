namespace UA.Facade.DTO.Common;

/// <summary>The file types of an export (FR-SEC-12, SR-17).</summary>
public enum ExportFormat
{
    Excel,
    Csv,

    /// <summary>Waits for the PDF library of ADR-0016 (questions.md Q-27).</summary>
    Pdf
}

/// <summary>How a column is written, so that Excel can sort and count it (UI-61 for the look).</summary>
public enum ExportColumnKind
{
    Text,
    Number,
    Date,
    DateTime,
    Money
}

public sealed record ExportColumn(string Heading, ExportColumnKind Kind = ExportColumnKind.Text);

/// <summary>A list as it leaves the system: no entity and no library type, so the writer can be replaced.</summary>
/// <param name="Title">The heading above the table in Excel and PDF.</param>
/// <param name="FileStem">The file name without date and extension, for example "audit-log".</param>
/// <param name="Notes">Lines under the title: the filters, who exported and when.</param>
/// <param name="Rows">One value per column: string, number, <see cref="DateOnly"/> or <see cref="DateTimeOffset"/>, or null.</param>
public sealed record ExportTable(
    string Title, string FileStem, IReadOnlyList<string> Notes, IReadOnlyList<ExportColumn> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows);
