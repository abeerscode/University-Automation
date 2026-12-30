using System.Globalization;
using SkiaSharp;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Integration;

namespace UA.Integration.Reporting;

/// <summary>
/// An official document on A4 (SR-17, UI-63, ADR-0016): the university, the title and the number, then the facts, the table with its total,
/// and the notes. It goes on over the pages when the table is long.
/// </summary>
internal sealed class PdfDocumentWriter : IDocumentWriter
{
    private const string University = "University Automation System";
    private const float Width = 595.28f; // A4 in points
    private const float Height = 841.89f;
    private const float Margin = 48;
    private const float Footer = 24;
    private const float Padding = 6;
    private const float LabelWidth = 130;

    public FileDownload Write(PrintedDocument document)
    {
        using var stream = new MemoryStream();
        using (var job = new Job(document, stream))
            job.Run();
        return new FileDownload(document.FileStem + ".pdf", "application/pdf", stream.ToArray());
    }

    private sealed class Job(PrintedDocument document, Stream stream) : IDisposable
    {
        private readonly SKDocument _pdf = SKDocument.CreatePdf(stream, new SKDocumentPdfMetadata { Title = $"{document.Title} {document.Number}", Creator = University });
        private readonly PdfFont _title = new(isBold: true, 16);
        private readonly PdfFont _bold = new(isBold: true, 10);
        private readonly PdfFont _text = new(isBold: false, 10);
        private readonly PdfFont _stamp = new(isBold: true, 64);
        private readonly SKPaint _line = new() { Color = new SKColor(0x94, 0x94, 0x94), StrokeWidth = 0.6f, Style = SKPaintStyle.Stroke };
        private SKCanvas _canvas = null!;
        private float _top;
        private int _pageNumber;

        public void Run()
        {
            StartPage();
            Draw(_bold, University, Margin);
            _top += _bold.LineHeight + 10;
            Draw(_title, document.Title, Margin);
            _bold.Draw(_canvas, document.Number, Width - Margin - _bold.Measure(document.Number), _top + 5);
            _top += _title.LineHeight + 6;
            Rule();
            foreach (var fact in document.Facts)
                WriteCells([(_text, fact.Label, false), (_bold, fact.Value, false)], [LabelWidth, Width - (2 * Margin) - LabelWidth], withLine: false);
            _top += 10;
            if (document.Table is { } table)
                WriteTable(table);
            _top += 14;
            foreach (var line in document.Notes.SelectMany(note => _text.Wrap(note, Width - (2 * Margin))))
            {
                Reserve(_text.LineHeight);
                Draw(_text, line, Margin);
                _top += _text.LineHeight;
            }

            _pdf.EndPage();
            _pdf.Close();
        }

        public void Dispose()
        {
            _pdf.Dispose();
            _title.Dispose();
            _bold.Dispose();
            _text.Dispose();
            _stamp.Dispose();
            _line.Dispose();
        }

        private void WriteTable(DocumentTable table)
        {
            // Columns of numbers take what they need, the others share the rest.
            var widths = new float[table.Headings.Count];
            foreach (var column in table.NumberColumns)
                widths[column] = Math.Max(_bold.Measure(table.Headings[column]), table.Rows.Select(r => _text.Measure(r[column])).DefaultIfEmpty().Max()) + (2 * Padding) + 24;
            var others = table.Headings.Count - table.NumberColumns.Count;
            var rest = Width - (2 * Margin) - widths.Sum();
            for (var column = 0; column < widths.Length; column++)
                if (!table.NumberColumns.Contains(column))
                    widths[column] = rest / others;

            Rule();
            WriteCells([.. table.Headings.Select((h, i) => (_bold, h, table.NumberColumns.Contains(i)))], widths, withLine: true);
            foreach (var row in table.Rows)
                WriteCells([.. row.Select((v, i) => (_text, v, table.NumberColumns.Contains(i)))], widths, withLine: true);
            if (document.Total is { } total)
                WriteCells([(_bold, total.Label, false), (_bold, total.Value, true)], [Width - (2 * Margin) - 160, 160], withLine: true);
        }

        private void WriteCells(IReadOnlyList<(PdfFont Font, string Text, bool IsRight)> cells, float[] widths, bool withLine)
        {
            var padding = withLine ? Padding : 1;
            var wrapped = cells.Select((c, i) => c.Font.Wrap(c.Text, widths[i] - (2 * Padding))).ToList();
            var height = (wrapped.Max(w => w.Count) * _text.LineHeight) + (2 * padding);
            Reserve(height);
            var left = Margin;
            for (var i = 0; i < cells.Count; i++)
            {
                var top = _top + padding;
                foreach (var line in wrapped[i])
                {
                    var x = cells[i].IsRight ? left + widths[i] - Padding - cells[i].Font.Measure(line) : left + (withLine ? Padding : 0);
                    cells[i].Font.Draw(_canvas, line, x, top);
                    top += _text.LineHeight;
                }
                left += widths[i];
            }

            _top += height;
            if (withLine)
                Rule();
        }

        private void Rule() => _canvas.DrawLine(Margin, _top, Width - Margin, _top, _line);

        private void Draw(PdfFont font, string text, float left) => font.Draw(_canvas, text, left, _top);

        private void Reserve(float height)
        {
            if (_top + height <= Height - Margin - Footer)
                return;
            _pdf.EndPage();
            StartPage();
        }

        private void StartPage()
        {
            _canvas = _pdf.BeginPage(Width, Height);
            _top = Margin;
            var number = string.Create(CultureInfo.InvariantCulture, $"{document.Number}, page {++_pageNumber}");
            _text.Draw(_canvas, number, Margin, Height - Margin - _text.LineHeight);
            if (document.Stamp is null)
                return;
            _canvas.Save();
            _canvas.RotateDegrees(-30, Width / 2, Height / 2);
            _stamp.Draw(_canvas, document.Stamp, (Width - _stamp.Measure(document.Stamp)) / 2, (Height / 2) - 40);
            _canvas.Restore();
        }
    }
}
