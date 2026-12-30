using System.Globalization;
using System.Text;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace UA.Integration.Reporting;

/// <summary>
/// One weight and size of text in a PDF (ADR-0016). Each part of a text is shaped with the font of its script, so Bangla conjuncts and
/// vowel signs come out right next to English words.
/// </summary>
internal sealed class PdfFont : IDisposable
{
    private readonly Script _latin;
    private readonly Script _bangla;
    private readonly SKPaint _paint = new() { Color = SKColors.Black, IsAntialias = true };

    public PdfFont(bool isBold, float size)
    {
        var weight = isBold ? "Bold" : "Regular";
        _latin = new Script($"NotoSans-{weight}.ttf", size);
        _bangla = new Script($"NotoSansBengali-{weight}.ttf", size);
        LineHeight = size * 1.45f; // the vowel signs above and below a Bangla line need the room
        Ascent = size * 1.05f;
    }

    public float LineHeight { get; }

    /// <summary>From the top of a line to its base line.</summary>
    public float Ascent { get; }

    public float Measure(string text) => Parts(text).Sum(p => p.Script.Measure(p.Text));

    /// <param name="top">The top of the line, not its base line.</param>
    public void Draw(SKCanvas canvas, string text, float left, float top)
    {
        foreach (var (script, part) in Parts(text))
        {
            script.Draw(canvas, part, left, top + Ascent, _paint);
            left += script.Measure(part);
        }
    }

    /// <summary>The lines of a text in a column: broken between words, and inside a word only when it is longer than a line.</summary>
    public IReadOnlyList<string> Wrap(string text, float width)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var line = "";
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries).SelectMany(w => BreakWord(w, width)))
            {
                var longer = line.Length == 0 ? word : $"{line} {word}";
                if (line.Length == 0 || Measure(longer) <= width)
                {
                    line = longer;
                    continue;
                }
                lines.Add(line);
                line = word;
            }
            lines.Add(line);
        }
        return lines;
    }

    public void Dispose()
    {
        _latin.Dispose();
        _bangla.Dispose();
        _paint.Dispose();
    }

    private IEnumerable<string> BreakWord(string word, float width)
    {
        if (Measure(word) <= width)
            return [word];
        var pieces = new List<string>();
        var piece = "";
        var elements = StringInfo.GetTextElementEnumerator(word); // a letter stays together with its signs
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement();
            if (piece.Length > 0 && Measure(piece + element) > width)
            {
                pieces.Add(piece);
                piece = "";
            }
            piece += element;
        }
        pieces.Add(piece);
        return pieces;
    }

    private IEnumerable<(Script Script, string Text)> Parts(string text)
    {
        var part = new StringBuilder();
        var isBangla = false;
        foreach (var letter in text.Where(c => !char.IsControl(c)))
        {
            var belongs = IsBangla(letter) || (isBangla && letter is '\u200C' or '\u200D'); // the joiners belong to the word around them
            if (part.Length > 0 && belongs != isBangla)
            {
                yield return (isBangla ? _bangla : _latin, part.ToString());
                part.Clear();
            }
            isBangla = belongs;
            part.Append(letter);
        }
        if (part.Length > 0)
            yield return (isBangla ? _bangla : _latin, part.ToString());
    }

    /// <summary>The Bengali block, with the taka sign, and the two full stops that Bangla shares with other scripts.</summary>
    private static bool IsBangla(char letter) => letter is (>= '\u0980' and <= '\u09FF') or '\u0964' or '\u0965';

    private sealed class Script : IDisposable
    {
        private readonly SKTypeface _typeface;
        private readonly SKShaper _shaper;
        private readonly SKFont _font;
        private readonly Dictionary<string, float> _widths = [];

        public Script(string file, float size)
        {
            using var data = typeof(PdfFont).Assembly.GetManifestResourceStream(file) ?? throw new InvalidOperationException($"The font {file} is missing in UA.Integration.");
            _typeface = SKTypeface.FromStream(data);
            _shaper = new SKShaper(_typeface);
            _font = new SKFont(_typeface, size) { Subpixel = true };
        }

        public float Measure(string text)
        {
            if (!_widths.TryGetValue(text, out var width))
                _widths[text] = width = _shaper.Shape(text, _font).Width;
            return width;
        }

        public void Draw(SKCanvas canvas, string text, float left, float baseLine, SKPaint paint) =>
            canvas.DrawShapedText(_shaper, text, left, baseLine, SKTextAlign.Left, _font, paint);

        public void Dispose()
        {
            _font.Dispose();
            _shaper.Dispose();
            _typeface.Dispose();
        }
    }
}
