namespace UA.Facade.Interface.Integration;

/// <summary>The backup files that SQL Server wrote, as the site sees them (FR-SEC-13).</summary>
public interface IBackupFiles
{
    /// <summary>The path to give to SQL Server for a file of this name.</summary>
    string ServerPath(string fileName);

    /// <summary>Whether the site can see the backup folder.</summary>
    bool CanSeeFolder();

    /// <summary>The size in bytes, or null when there is no such file.</summary>
    long? FindSize(string fileName);

    /// <summary>Copies the file to the other place. A copy that breaks off never looks like a complete one.</summary>
    Task CopyOffsiteAsync(string fileName, CancellationToken cancellationToken = default);

    /// <summary>Removes the file and its off-site copy. A file that is missing already is no error.</summary>
    void Remove(string fileName);
}
