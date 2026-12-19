using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The events that send a message. (SR-16, FR-SEC-15, Section 12.2)</summary>
public class NotificationEvent : AuditableEntity
{
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public ICollection<NotificationTemplate> Templates { get; } = [];
}
