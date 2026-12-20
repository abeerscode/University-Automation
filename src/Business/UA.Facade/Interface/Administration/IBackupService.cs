using UA.Facade.DTO.Administration;
using UA.Framework.Common;
using UA.Framework.Exceptions;

namespace UA.Facade.Interface.Administration;

/// <summary>The backup page of the System Administrator (FR-SEC-13).</summary>
public interface IBackupService
{
    Task<BackupStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>Every backup, the newest first.</summary>
    Task<PagedResult<BackupRunDto>> ListAsync(int page, CancellationToken cancellationToken = default);

    /// <summary>Asks for a full backup now. It runs in the background.</summary>
    /// <exception cref="BusinessRuleException">The backups are not set up, or one waits or runs already.</exception>
    Task RequestBackupAsync(CancellationToken cancellationToken = default);

    /// <summary>Asks for a restore test of the newest backups (NFR-AVL-03). It runs in the background, on a copy.</summary>
    /// <exception cref="BusinessRuleException">There is nothing to test, or a test waits or runs already.</exception>
    Task RequestRestoreTestAsync(CancellationToken cancellationToken = default);

    /// <summary>The full backups that a recovery can have used, the newest first.</summary>
    Task<IReadOnlyList<BackupRunDto>> ListFullBackupsAsync(CancellationToken cancellationToken = default);

    /// <summary>Keeps the facts of a recovery that was done on the server.</summary>
    Task RecordRecoveryAsync(RecoveryRecord recovery, CancellationToken cancellationToken = default);
}

/// <summary>The work behind the backup page, called by the background job.</summary>
public interface IBackupJobService
{
    /// <summary>Queues what is due in this lane and runs the next job of it.</summary>
    /// <returns>What went wrong, for the log of the site; null when nothing did.</returns>
    Task<string?> RunAsync(BackupLane lane, CancellationToken cancellationToken = default);
}
