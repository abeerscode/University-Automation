namespace UA.Facade.DTO.Administration;

/// <summary>The kinds of backup work that run side by side.</summary>
public enum BackupLane
{
    Log,
    FullAndTest,
    Offsite
}

/// <param name="IsSetUp">False when no backup folder is set.</param>
/// <param name="Problems">What is wrong, each with what to do. Empty when the backups are in order.</param>
/// <param name="LastFull">When the newest successful full backup started.</param>
/// <param name="LastLog">When the newest successful log backup started.</param>
/// <param name="LastTest">When the newest successful restore test started.</param>
/// <param name="Jobs">Work that waits or runs, and the last that failed.</param>
/// <param name="Restores">The newest restore tests and recoveries.</param>
/// <param name="MayRun">Whether the user may start backups and tests.</param>
public sealed record BackupStatusDto(
    bool IsSetUp, IReadOnlyList<string> Problems, DateTimeOffset? LastFull, DateTimeOffset? LastLog, DateTimeOffset? LastTest,
    IReadOnlyList<BackupJobDto> Jobs, IReadOnlyList<RestoreRunDto> Restores, bool MayRun);

/// <param name="JobType">What the job does.</param>
/// <param name="Status">Queued, Running, Completed or Failed.</param>
/// <param name="Percentage">How far it is (SR-15).</param>
/// <param name="AskedBy">Null for the schedule.</param>
public sealed record BackupJobDto(string JobType, string Status, int Percentage, string? AskedBy, DateTimeOffset AskedAt, string? ErrorMessage);

/// <param name="KeepAs">Daily or Monthly; null for a log backup.</param>
/// <param name="IsCopiedOffsite">Whether the second copy exists.</param>
/// <param name="RemovedAt">When the file was removed under the retention rule.</param>
public sealed record BackupRunDto(
    int Id, string Kind, string Status, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt, string FileName, long? SizeBytes,
    string? KeepAs, bool IsCopiedOffsite, DateTimeOffset? RemovedAt, string? ErrorMessage);

/// <param name="RestoredTo">The point in time that the restored data reached.</param>
public sealed record RestoreRunDto(
    string Purpose, string Status, string BackupFile, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt, DateTimeOffset? RestoredTo,
    string? Notes, string? EnteredBy);

/// <summary>A recovery that was done on the server with the restore script.</summary>
/// <param name="BackupRunId">The full backup that was restored.</param>
/// <param name="RestoredTo">The point in time that the data reached.</param>
public sealed record RecoveryRecord(
    int BackupRunId, DateTimeOffset StartedAt, DateTimeOffset FinishedAt, DateTimeOffset RestoredTo, string Notes);
