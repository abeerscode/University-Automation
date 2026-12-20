namespace UA.Framework.Options;

/// <summary>
/// Where the backups go (FR-SEC-13). Set it through environment variables (<c>Backup__Folder</c> and so on). Without a
/// folder no backup is made, and the backup page says so.
/// </summary>
public sealed class BackupOptions
{
    public const string SectionName = "Backup";

    /// <summary>The folder as SQL Server sees it. SQL Server writes the files, not the site.</summary>
    public string Folder { get; set; } = "";

    /// <summary>The same folder as the site sees it. Empty when both see it under the same path.</summary>
    public string SiteFolder { get; set; } = "";

    /// <summary>A folder at another place, for example a mounted share, for the second copy (NFR-AVL-03).</summary>
    public string OffsiteFolder { get; set; } = "";

    /// <summary>The certificate in the master database that encrypts the backups. Without it they cannot be restored.</summary>
    public string Certificate { get; set; } = "";

    /// <summary>The hour of the day, 0 to 23, from which the daily full backup is made.</summary>
    public int DailyHour { get; set; } = 2;

    public bool IsSetUp => Folder.Length > 0;
}
