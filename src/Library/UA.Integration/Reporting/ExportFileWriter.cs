using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Integration;
using UA.Framework.Time;

namespace UA.Integration.Reporting;

/// <summary>Excel with ClosedXML (ADR-0013), CSV without a library, and PDF with SkiaSharp (ADR-0016).</summary>
internal sealed class ExportFileWriter(IClock clock) : IExportFileWriter
{
    private const string ExcelType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string CsvType = "text/csv; charset=utf-8";
    private const string PdfType = "application/pdf";

    /// <summary>The longest text one Excel cell holds.</summary>
    private const int MaxCellText = 32_767;

    /// <summary>Column widths are measured on the first rows only; measuring every row of a long list is slow.</summary>
    private const int MeasuredRows = 500;

    private const double MaxColumnWidth = 60;

    public bool Supports(ExportFormat format) => format is ExportFormat.Excel or ExportFormat.Csv or ExportFormat.Pdf;

    public FileDownload Write(ExportTable table, ExportFormat format) => format switch
    {
        ExportFormat.Excel => new FileDownload(FileName(table, "xlsx"), ExcelType, Excel(table)),
        ExportFormat.Csv => new FileDownload(FileName(table, "csv"), CsvType, Csv(table)),
        ExportFormat.Pdf => new FileDownload(FileName(table, "pdf"), PdfType, PdfTableWriter.Write(table)),
        _ => throw new NotSupportedException($"{format} is not a file type of an export.")
    };

    private string FileName(ExportTable table, string extension) =>
        $"{table.FileStem}-{clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.{extension}";

    private static byte[] Excel(ExportTable table)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(SheetName(table.Title));

        var row = 1;
        sheet.Cell(row, 1).Value = Clean(table.Title);
        sheet.Cell(row, 1).Style.Font.SetBold().Font.SetFontSize(14);
        foreach (var note in table.Notes)
            sheet.Cell(++row, 1).Value = Clean(note);

        var headingRow = row + 2;
        for (var column = 0; column < table.Columns.Count; column++)
        {
            var cell = sheet.Cell(headingRow, column + 1);
            cell.Value = Clean(table.Columns[column].Heading);
            cell.Style.Font.SetBold();
        }

        row = headingRow;
        foreach (var values in table.Rows)
        {
            row++;
            for (var column = 0; column < table.Columns.Count; column++)
                SetCell(sheet.Cell(row, column + 1), table.Columns[column].Kind, column < values.Count ? values[column] : null);
        }

        if (table.Columns.Count > 0)
        {
            sheet.Range(headingRow, 1, row, table.Columns.Count).SetAutoFilter();
            sheet.SheetView.FreezeRows(headingRow);
            var columns = sheet.Columns(1, table.Columns.Count);
            columns.AdjustToContents(headingRow, Math.Min(row, headingRow + MeasuredRows));
            foreach (var column in columns)
                column.Width = Math.Min(column.Width, MaxColumnWidth);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>Dates, times and amounts stay numbers in Excel, so they sort and add up; they look as UI-61 says.</summary>
    private static void SetCell(IXLCell cell, ExportColumnKind kind, object? value)
    {
        switch (value)
        {
            case null:
                return;
            case DateTimeOffset time:
                cell.Value = time.DateTime; // the clock time of Dhaka, as stored (ADR-0008)
                cell.Style.NumberFormat.Format = "d mmm yyyy, h:mm AM/PM";
                return;
            case DateOnly date:
                cell.Value = date.ToDateTime(TimeOnly.MinValue);
                cell.Style.NumberFormat.Format = "d mmm yyyy";
                return;
            case int or long or decimal or double:
                cell.Value = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                cell.Style.NumberFormat.Format = kind == ExportColumnKind.Money ? "\"৳\" #,##0.00" : "General";
                return;
            default:
                // Text is written as text: a value that starts with "=" never becomes a formula.
                cell.Value = Clean(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
                return;
        }
    }

    private static byte[] Csv(ExportTable table)
    {
        var text = new StringBuilder();
        text.AppendJoin(',', table.Columns.Select(column => CsvField(column.Heading))).Append("\r\n");
        foreach (var values in table.Rows)
        {
            text.AppendJoin(',', table.Columns.Select((column, index) =>
                CsvField(CsvText(column.Kind, index < values.Count ? values[index] : null)))).Append("\r\n");
        }

        // With the byte order mark Excel reads the Bangla letters as UTF-8.
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    private static string CsvText(ExportColumnKind kind, object? value) => value switch
    {
        null => "",
        DateTimeOffset time => time.ToString("d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture),
        DateOnly date => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture),
        decimal amount when kind == ExportColumnKind.Money => amount.ToString("0.00", CultureInfo.InvariantCulture),
        IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
        _ => Escape(value.ToString() ?? "")
    };

    /// <summary>
    /// A text that starts like a formula gets a leading apostrophe, so a spreadsheet does not run it (CSV injection).
    /// Numbers and dates are written by the system and are never escaped.
    /// </summary>
    private static string Escape(string text) =>
        text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + text : text;

    private static string CsvField(string text) =>
        text.IndexOfAny([',', '"', '\r', '\n']) < 0 ? text : "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    /// <summary>Excel files cannot hold control characters, and a cell holds at most 32,767 characters.</summary>
    private static string Clean(string text)
    {
        var clean = new string([.. text.Where(c => c >= ' ' || c is '\t' or '\n' or '\r')]);
        return clean.Length > MaxCellText ? clean[..MaxCellText] : clean;
    }

    /// <summary>A sheet name has at most 31 characters and none of : \ / ? * [ ].</summary>
    private static string SheetName(string title)
    {
        var name = new string([.. title.Where(c => c is not (':' or '\\' or '/' or '?' or '*' or '[' or ']'))]).Trim();
        return name.Length == 0 ? "Export" : name.Length > 31 ? name[..31] : name;
    }
}
