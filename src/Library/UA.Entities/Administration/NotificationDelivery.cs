using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The email and SMS queue, with the delivery status of each message. (SR-16, NFR-INT-07 to NFR-INT-09)</summary>
public class NotificationDelivery : AuditableEntity, ITemporaryRecord
{
    public int NotificationId { get; set; }

    public Notification Notification { get; set; } = null!;

    public NotificationChannel Channel { get; set; }

    public string Destination { get; set; } = "";

    public string? Subject { get; set; }

    public string Body { get; set; } = "";

    public int? VerificationTokenId { get; set; }

    public VerificationToken? VerificationToken { get; set; }

    public DeliveryStatus Status { get; set; }

    public int AttemptCount { get; set; }

    public DateTimeOffset? NextAttemptAt { get; set; }

    public DateTimeOffset? SentAt { get; set; }

    public string? ProviderMessageId { get; set; }

    public string? LastError { get; set; }
}
