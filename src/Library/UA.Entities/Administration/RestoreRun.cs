using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>Restores, including the quarterly test. (FR-SEC-13, NFR-AVL-02, NFR-AVL-03)</summary>
public class RestoreRun : AuditableEntity
{
    public int BackupRunId { get; set; }

    public BackupRun BackupRun { get; set; } = null!;

    public RestorePurpose Purpose { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    public RunStatus Status { get; set; }

    public DateTimeOffset? RestoredTo { get; set; }

    public string? Notes { get; set; }
}
