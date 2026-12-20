namespace UA.Facade.Rules.Common;

/// <summary>SR-20: the type of a file is read from its first bytes, because a name or a header can say anything.</summary>
public static class FileContent
{
    private static readonly (string ContentType, byte[] Start)[] Signatures =
    [
        ("application/pdf", "%PDF-"u8.ToArray()),
        ("image/jpeg", [0xFF, 0xD8, 0xFF]),
        ("image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
    ];

    /// <summary>Null when the type is not known. TODO FR-SEC-14: Excel and CSV files for the imports.</summary>
    public static string? DetectType(ReadOnlySpan<byte> content)
    {
        foreach (var (contentType, start) in Signatures)
        {
            if (content.StartsWith(start))
                return contentType;
        }

        return null;
    }
}
