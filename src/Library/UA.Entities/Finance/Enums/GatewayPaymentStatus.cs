namespace UA.Entities.Finance.Enums;

/// <summary>The state of one attempt to pay online (NFR-INT-03, NFR-INT-05).</summary>
public enum GatewayPaymentStatus
{
    Pending,
    Successful,
    Failed,
    Unconfirmed,
    Mismatch
}
