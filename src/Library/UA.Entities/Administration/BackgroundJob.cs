using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The state and progress of each long job. (SR-15, SR-24, FR-SEC-05, FR-SEC-07, ADR-0007)</summary>
public class BackgroundJob : AuditableEntity, ITemporaryRecord
{
    public string JobType { get; set; } = "";

    public int? ActingAppointmentId { get; set; }

    public ActingAppointment? ActingAppointment { get; set; }

    public string? Parameters { get; set; }

    public string? DeduplicationKey { get; set; }

    public JobStatus Status { get; set; }

    public decimal ProgressPercent { get; set; }

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    public DateTimeOffset? HeartbeatAt { get; set; }

    public int AttemptCount { get; set; }

    public string? ErrorMessage { get; set; }

    public int? ImportBatchId { get; set; }

    public ImportBatch? ImportBatch { get; set; }

    public int? ResultDocumentId { get; set; }

    public UploadedDocument? ResultDocument { get; set; }
}
