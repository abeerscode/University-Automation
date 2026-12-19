using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The text of each event per channel. (FR-SEC-15, SR-16, NFR-PRV-04)</summary>
public class NotificationTemplate : AuditableEntity
{
    public int NotificationEventId { get; set; }

    public NotificationEvent NotificationEvent { get; set; } = null!;

    public NotificationChannel Channel { get; set; }

    public string? Subject { get; set; }

    public string Body { get; set; } = "";

    public bool IsEnabled { get; set; }
}
