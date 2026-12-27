using System.Globalization;
using System.IO.Compression;
using System.Text;
using ClosedXML.Excel;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Integration;
using UA.Framework.Exceptions;

namespace UA.Integration.Import;

/// <summary>SR-18: Excel with ClosedXML (ADR-0013), CSV (RFC 4180, UTF-8) without a library.</summary>
internal sealed class ImportFileReader : IImportFileReader
{
    private const string RuleId = "SR-18";
    private const string Csv = "text/csv";
    private const int MaxColumns = 50;

    /// <summary>A small archive can unpack to many gigabytes.</summary>
    private const long MaxUnpackedBytes = 200 * 1024 * 1024;

    public IReadOnlyList<ImportFileRow> Read(byte[] content, string contentType, int maxRows)
    {
        List<ImportFileRow> rows = [];
        foreach (var (rowNo, cells) in contentType == Csv ? ReadCsv(content) : ReadExcel(content))
        {
            if (cells.All(c => c.Length == 0))
                continue;
            if (cells.Count > MaxColumns)
                throw Refuse($"Row {rowNo} has more than {MaxColumns} columns. Start from the template.");
            rows.Add(new ImportFileRow(rowNo, cells));
            if (rows.Count == maxRows)
                break;
        }

        return rows;
    }

    private static List<(int RowNo, List<string> Cells)> ReadExcel(byte[] content)
    {
        try
        {
            using (var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read))
                if (archive.Entries.Sum(e => e.Length) > MaxUnpackedBytes)
                    throw Refuse("The Excel file is too large when it is opened. Copy only the table into a new file.");

            using var workbook = new XLWorkbook(new MemoryStream(content));
            var sheets = workbook.Worksheets.Where(s => s.LastCellUsed() is not null).ToList();
            if (sheets.Count > 1)
                throw Refuse("The Excel file has more than one sheet with data. Keep only the sheet to import.");
            return sheets.Count == 0
                ? []
                : [.. sheets[0].RowsUsed().Select(row => (row.RowNumber(), CellsOf(row)))];
        }
        catch (Exception exception) when (exception is not BusinessRuleException)
        {
            // The library has no exception of its own for a damaged or protected file.
            throw Refuse("The Excel file cannot be opened. Open it in Excel, remove a password, and save it again as .xlsx.");
        }
    }

    private static List<string> CellsOf(IXLRow row)
    {
        var last = row.LastCellUsed()?.Address.ColumnNumber ?? 0;
        // One more than allowed is enough to refuse the row.
        return [.. Enumerable.Range(1, Math.Min(last, MaxColumns + 1)).Select(column => TextOf(row.Cell(column)))];
    }

    /// <summary>What a formula gave when the file was saved counts; it is not computed again.</summary>
    private static string TextOf(IXLCell cell)
    {
        var value = cell.HasFormula ? cell.CachedValue : cell.Value;
        return value.Type switch
        {
            XLDataType.Number => ((decimal)value.GetNumber()).ToString("0.##########", CultureInfo.InvariantCulture),
            XLDataType.DateTime => value.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            XLDataType.Blank => "",
            _ => value.ToString(CultureInfo.InvariantCulture).Trim()
        };
    }

    private static IEnumerable<(int RowNo, List<string> Cells)> ReadCsv(byte[] content)
    {
        using var reader = new StreamReader(new MemoryStream(content), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var text = reader.ReadToEnd();
        var cells = new List<string>();
        var cell = new StringBuilder();
        var (rowNo, isQuoted) = (1, false);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (isQuoted)
            {
                if (c != '"')
                    cell.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"')
                    cell.Append(text[++i]);
                else
                    isQuoted = false;
            }
            else if (c == '"' && cell.Length == 0)
            {
                isQuoted = true;
            }
            else if (c is ',' or '\n')
            {
                cells.Add(cell.ToString().Trim());
                cell.Clear();
                if (c == ',')
                    continue;
                yield return (rowNo++, cells);
                cells = [];
            }
            else
            {
                cell.Append(c); // a carriage return goes with the trim
            }
        }

        if (isQuoted)
            throw Refuse($"In row {rowNo} a quotation mark is opened but not closed. Correct it, or save the file from Excel again.");
        cells.Add(cell.ToString().Trim());
        yield return (rowNo, cells);
    }

    private static BusinessRuleException Refuse(string message) => new(RuleId, message);
}
