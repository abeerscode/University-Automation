using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>One message to one user; it is also the in-app notice. (SR-16, FR-SEC-10, NFR-INT-08, NFR-INT-09)</summary>
public class Notification : AuditableEntity, ITemporaryRecord
{
    public int RecipientId { get; set; }

    public UserAccount Recipient { get; set; } = null!;

    public int NotificationEventId { get; set; }

    public NotificationEvent NotificationEvent { get; set; } = null!;

    public string EventKey { get; set; } = "";

    public string Title { get; set; } = "";

    public string Body { get; set; } = "";

    public string? LinkPath { get; set; }

    public DateTimeOffset? ReadAt { get; set; }

    public ICollection<NotificationDelivery> Deliveries { get; } = [];
}
