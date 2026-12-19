using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>Security incidents with time, cause and action. (NFR-PRV-05)</summary>
public class SecurityIncident : AuditableEntity
{
    public DateTimeOffset OccurredAt { get; set; }

    public IncidentSeverity Severity { get; set; }

    public string Cause { get; set; } = "";

    public string? ActionTaken { get; set; }

    public int? UserAccountId { get; set; }

    public UserAccount? UserAccount { get; set; }

    public string? SourceAddress { get; set; }

    public DateTimeOffset? AlertedAt { get; set; }

    public DateTimeOffset? ResolvedAt { get; set; }
}
