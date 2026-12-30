namespace UA.Facade.DTO.Common;

/// <summary>The file types of an export (FR-SEC-12, SR-17).</summary>
public enum ExportFormat
{
    Excel,
    Csv,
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

/// <summary>An official document of one page or more, such as a receipt (SR-17).</summary>
/// <param name="Title">For example "Payment receipt".</param>
/// <param name="Number">The number of the document.</param>
/// <param name="FileStem">The file name without the extension.</param>
/// <param name="Stamp">A word across the page, for example "VOID"; null for none.</param>
/// <param name="Facts">Lines such as "Student ID" and "26010001".</param>
/// <param name="Table">The headings and rows; null for a document without a table.</param>
/// <param name="Total">The last row of the table; null for none.</param>
/// <param name="Notes">Lines below the table.</param>
public sealed record PrintedDocument(
    string Title, string Number, string FileStem, string? Stamp, IReadOnlyList<DocumentFact> Facts, DocumentTable? Table, DocumentFact? Total, IReadOnlyList<string> Notes);

public sealed record DocumentFact(string Label, string Value);

/// <param name="NumberColumns">The columns that are aligned to the right.</param>
public sealed record DocumentTable(IReadOnlyList<string> Headings, IReadOnlyList<IReadOnlyList<string>> Rows, IReadOnlyCollection<int> NumberColumns);
