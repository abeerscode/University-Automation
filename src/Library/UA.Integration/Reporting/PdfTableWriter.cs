using System.Globalization;
using SkiaSharp;
using UA.Facade.DTO.Common;

namespace UA.Integration.Reporting;

/// <summary>
/// A list as a PDF on A4 (FR-SEC-12, ADR-0016): the title and the notes, then the table, which goes on over the pages with its heading
/// row repeated. The university and the page number stand at the bottom of each page.
/// </summary>
internal static class PdfTableWriter
{
    private const float ShortSide = 595.28f; // A4 in points
    private const float LongSide = 841.89f;
    private const float Margin = 36;
    private const float Footer = 24;
    private const float Padding = 4;
    private const float SmallestColumn = 36;

    /// <summary>More columns than this are printed on a page that lies on its side.</summary>
    private const int ColumnsOfUprightPage = 5;

    /// <summary>The widths come from the first rows only; measuring every row of a long list is slow.</summary>
    private const int MeasuredRows = 300;

    private static readonly SKColor Line = new(0xDD, 0xDD, 0xDD);
    private static readonly SKColor Heading = new(0xF5, 0xF5, 0xF5);

    public static byte[] Write(ExportTable table)
    {
        using var stream = new MemoryStream();
        using (var job = new Job(table, stream))
            job.Run();
        return stream.ToArray();
    }

    private sealed class Job : IDisposable
    {
        private readonly ExportTable _table;
        private readonly SKDocument _document;
        private readonly PdfFont _title = new(isBold: true, 14);
        private readonly PdfFont _bold = new(isBold: true, 8.5f);
        private readonly PdfFont _text = new(isBold: false, 8.5f);
        private readonly SKPaint _line = new() { Color = Line, StrokeWidth = 0.6f, Style = SKPaintStyle.Stroke };
        private readonly SKPaint _fill = new() { Color = Heading, Style = SKPaintStyle.Fill };
        private readonly SKSize _page;
        private readonly float[] _widths;
        private SKCanvas _canvas = null!;
        private float _top;
        private int _pageNumber;

        public Job(ExportTable table, Stream stream)
        {
            _table = table;
            _document = SKDocument.CreatePdf(stream, new SKDocumentPdfMetadata { Title = table.Title, Creator = "University Automation System" });
            _page = table.Columns.Count > ColumnsOfUprightPage ? new SKSize(LongSide, ShortSide) : new SKSize(ShortSide, LongSide);
            _widths = FindWidths();
        }

        private float Bottom => _page.Height - Margin - Footer;

        public void Run()
        {
            StartPage();
            WriteLines(_title, _table.Title);
            foreach (var note in _table.Notes)
                WriteLines(_text, note);
            _top += 8;
            WriteRow(_bold, [.. _table.Columns.Select(c => c.Heading)], isHeading: true);
            foreach (var row in _table.Rows)
                WriteRow(_text, [.. _table.Columns.Select((c, i) => TextOf(c.Kind, i < row.Count ? row[i] : null))], isHeading: false);
            _document.EndPage();
            _document.Close();
        }

        public void Dispose()
        {
            _document.Dispose();
            _title.Dispose();
            _bold.Dispose();
            _text.Dispose();
            _line.Dispose();
            _fill.Dispose();
        }

        private void StartPage()
        {
            if (_pageNumber > 0)
                _document.EndPage();
            _canvas = _document.BeginPage(_page.Width, _page.Height);
            _top = Margin;
            var number = string.Create(CultureInfo.InvariantCulture, $"Page {++_pageNumber}");
            _text.Draw(_canvas, "University Automation System", Margin, _page.Height - Margin - _text.LineHeight);
            _text.Draw(_canvas, number, _page.Width - Margin - _text.Measure(number), _page.Height - Margin - _text.LineHeight);
        }

        private void WriteLines(PdfFont font, string text)
        {
            foreach (var line in font.Wrap(text, _page.Width - (2 * Margin)))
            {
                if (_top + font.LineHeight > Bottom)
                    StartPage();
                font.Draw(_canvas, line, Margin, _top);
                _top += font.LineHeight;
            }
        }

        /// <summary>A row stays on one page, unless it is longer than a page.</summary>
        private void WriteRow(PdfFont font, IReadOnlyList<string> values, bool isHeading)
        {
            var cells = values.Select((v, i) => font.Wrap(v, _widths[i] - (2 * Padding))).ToList();
            var rest = cells.Count == 0 ? 0 : cells.Max(c => c.Count);
            for (var first = 0; rest > 0;)
            {
                var fitting = (int)((Bottom - _top - (2 * Padding)) / font.LineHeight);
                var headingLines = _pageNumber > 1 && !isHeading ? 0 : 1;
                if (fitting < rest && _top > Margin + (4 * font.LineHeight * headingLines) + 40)
                {
                    StartPage();
                    if (!isHeading)
                        WriteRow(_bold, [.. _table.Columns.Select(c => c.Heading)], isHeading: true);
                    fitting = (int)((Bottom - _top - (2 * Padding)) / font.LineHeight);
                }
                var count = Math.Clamp(fitting, 1, rest);
                DrawCells(font, [.. cells.Select(c => c.Skip(first).Take(count).ToList())], count, isHeading);
                first += count;
                rest -= count;
            }
        }

        private void DrawCells(PdfFont font, List<List<string>> cells, int lineCount, bool isHeading)
        {
            var height = (lineCount * font.LineHeight) + (2 * Padding);
            var left = Margin;
            for (var i = 0; i < cells.Count; i++)
            {
                var box = SKRect.Create(left, _top, _widths[i], height);
                if (isHeading)
                    _canvas.DrawRect(box, _fill);
                _canvas.DrawRect(box, _line);
                for (var line = 0; line < cells[i].Count; line++)
                {
                    var text = cells[i][line];
                    var start = IsRight(_table.Columns[i].Kind) ? box.Right - Padding - font.Measure(text) : left + Padding;
                    font.Draw(_canvas, text, start, _top + Padding + (line * font.LineHeight));
                }
                left += _widths[i];
            }
            _top += height;
        }

        /// <summary>As wide as the texts need. When that is more than the page has, the wide columns give way first.</summary>
        private float[] FindWidths()
        {
            var room = _page.Width - (2 * Margin);
            var wanted = _table.Columns.Select((c, i) => Math.Max(SmallestColumn, (2 * Padding) + 1 + Math.Max(_bold.Measure(c.Heading),
                _table.Rows.Take(MeasuredRows).Select(r => _text.Measure(TextOf(c.Kind, i < r.Count ? r[i] : null))).DefaultIfEmpty(0).Max()))).ToArray();
            if (wanted.Sum() <= room)
                return wanted;

            var (low, high) = (0f, wanted.Max());
            for (var step = 0; step < 30; step++)
            {
                var limit = (low + high) / 2;
                if (wanted.Sum(w => Math.Min(w, limit)) > room)
                    high = limit;
                else
                    low = limit;
            }
            return [.. wanted.Select(w => Math.Min(w, low))];
        }

        private static bool IsRight(ExportColumnKind kind) => kind is ExportColumnKind.Number or ExportColumnKind.Money;

        /// <summary>UI-61.</summary>
        private static string TextOf(ExportColumnKind kind, object? value) => value switch
        {
            null => "",
            DateTimeOffset time => time.ToString("d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture),
            DateOnly date => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture),
            decimal amount when kind == ExportColumnKind.Money => "৳ " + amount.ToString("#,##0.00", CultureInfo.InvariantCulture),
            IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? ""
        };
    }
}
