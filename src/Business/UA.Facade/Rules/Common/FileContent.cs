using System.IO.Compression;
using System.Text;

namespace UA.Facade.Rules.Common;

/// <summary>SR-20: the type of a file is read from its content, because a name or a header can say anything.</summary>
public static class FileContent
{
    public const string Excel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string Csv = "text/csv";

    private static readonly (string ContentType, byte[] Start)[] Signatures =
    [
        ("application/pdf", "%PDF-"u8.ToArray()),
        ("image/jpeg", [0xFF, 0xD8, 0xFF]),
        ("image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
    ];

    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04];

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Null when the type is not known.</summary>
    public static string? DetectType(ReadOnlySpan<byte> content)
    {
        foreach (var (contentType, start) in Signatures)
        {
            if (content.StartsWith(start))
                return contentType;
        }

        if (content.StartsWith(Zip))
            return IsWorkbook(content.ToArray()) ? Excel : null;
        return IsCsv(content) ? Csv : null;
    }

    /// <summary>An Excel file is a ZIP archive with a workbook in it.</summary>
    private static bool IsWorkbook(byte[] content)
    {
        try
        {
            using var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
            return archive.GetEntry("xl/workbook.xml") is not null;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    /// <summary>A CSV file has no mark of its own: it is UTF-8 text without control characters, with commas and more than one line.</summary>
    private static bool IsCsv(ReadOnlySpan<byte> content)
    {
        if (!content.Contains((byte)',') || !content.Contains((byte)'\n'))
            return false;
        foreach (var one in content)
        {
            if (one < 0x20 && one is not ((byte)'\t' or (byte)'\r' or (byte)'\n'))
                return false;
        }

        try
        {
            StrictUtf8.GetCharCount(content);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }
}
