namespace UA.DataAccess.Interface.Common;

/// <summary>Backups of the whole database, made by SQL Server itself (FR-SEC-13).</summary>
public interface IDatabaseBackup
{
    string DatabaseName { get; }

    /// <summary>Writes an encrypted full backup to a new file.</summary>
    /// <param name="path">The file as SQL Server sees it.</param>
    /// <param name="certificate">The certificate in the master database that encrypts it (NFR-SEC-04).</param>
    /// <param name="progress">Receives the percentage.</param>
    /// <param name="cancellationToken">Stops the backup.</param>
    Task BackUpFullAsync(string path, string certificate, IProgress<int> progress, CancellationToken cancellationToken = default);

    /// <summary>Writes the transactions since the last log backup to a new file, encrypted.</summary>
    Task BackUpLogAsync(string path, string certificate, IProgress<int> progress, CancellationToken cancellationToken = default);

    /// <summary>Whether SQL Server finished writing this file, so that it can be restored.</summary>
    Task<bool> IsCompleteAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restores the files into a new database with a name of its own beside the real one, checks it for damage and removes
    /// this copy again. It never touches another database.
    /// </summary>
    /// <param name="fullPath">The full backup.</param>
    /// <param name="logPaths">The log backups made after it, in order.</param>
    /// <param name="progress">Receives the percentage.</param>
    /// <param name="cancellationToken">Stops the test.</param>
    Task TestRestoreAsync(string fullPath, IReadOnlyList<string> logPaths, IProgress<int> progress,
        CancellationToken cancellationToken = default);
}
