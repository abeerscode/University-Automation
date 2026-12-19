using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>Each backup and where it stands. (FR-SEC-13, NFR-AVL-02, NFR-AVL-03)</summary>
public class BackupRun : AuditableEntity
{
    public BackupKind Kind { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    public RunStatus Status { get; set; }

    public string FileName { get; set; } = "";

    public long? SizeBytes { get; set; }

    public bool IsEncrypted { get; set; }

    public DateTimeOffset? OffsiteCopiedAt { get; set; }

    public BackupRetention? KeepAs { get; set; }

    public DateTimeOffset? RemovedAt { get; set; }

    public string? ErrorMessage { get; set; }
}
