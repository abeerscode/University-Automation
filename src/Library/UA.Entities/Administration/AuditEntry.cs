using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>Who did what, and when. (FR-SEC-05, FR-SEC-07, FR-SEC-12, SR-13, NFR-SEC-06, NFR-PRV-01)</summary>
public class AuditEntry : EntityBase
{
    public DateTimeOffset OccurredAt { get; set; }

    public int? UserAccountId { get; set; }

    public UserAccount? UserAccount { get; set; }

    public int? ActingAppointmentId { get; set; }

    public ActingAppointment? ActingAppointment { get; set; }

    public string ModuleCode { get; set; } = "";

    public AuditAction Action { get; set; }

    public string EntityName { get; set; } = "";

    public string? EntityKey { get; set; }

    public string? Summary { get; set; }

    public string? SourceAddress { get; set; }

    public ICollection<AuditEntryChange> Changes { get; } = [];
}
