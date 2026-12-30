namespace UA.Entities.Finance.Enums;

/// <summary>A refund is Refunded when its transfer reference is recorded (FR-FIN-12).</summary>
public enum RefundStatus
{
    RefundPending,
    Refunded,
    Cancelled
}
