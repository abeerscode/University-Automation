namespace UA.Framework.Options;

/// <summary>Where uploaded files are kept (SR-20). Set it through environment variables (<c>FileStore__Key</c> and so on).</summary>
public sealed class FileStoreOptions
{
    public const string SectionName = "FileStore";

    /// <summary>A folder outside the public site, included in the backups.</summary>
    public string Folder { get; set; } = "";

    /// <summary>
    /// 32 random bytes in Base64, which encrypt the files (NFR-SEC-04). Without this key they cannot be read again, so
    /// keep a copy apart from the backups. In development a key is made in the folder when none is set.
    /// </summary>
    public string? Key { get; set; }
}
