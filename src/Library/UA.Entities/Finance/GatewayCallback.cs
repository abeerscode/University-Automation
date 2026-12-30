using UA.Entities.Common;
using UA.Entities.Finance.Enums;

namespace UA.Entities.Finance;

/// <summary>
/// Every message that arrived from a gateway, also a wrong or repeated one. (FR-FIN-05, NFR-INT-01, NFR-INT-02, SR-19)
/// </summary>
public class GatewayCallback : EntityBase
{
    public PaymentGateway Gateway { get; set; }

    public DateTimeOffset ReceivedAt { get; set; }

    /// <summary>IP address.</summary>
    public string? SourceAddress { get; set; }

    /// <summary>The signature or token was right.</summary>
    public bool IsVerified { get; set; }

    /// <summary>As sent; may name no attempt of ours, so it is no foreign key.</summary>
    public string? OrderNo { get; set; }

    /// <summary>As sent.</summary>
    public string? TransactionId { get; set; }

    /// <summary>As sent.</summary>
    public decimal? Amount { get; set; }

    /// <summary>When the attempt was found.</summary>
    public int? GatewayPaymentId { get; set; }

    public GatewayPayment? GatewayPayment { get; set; }

    /// <summary>Applied, Repeated, Rejected (not verified), Unknown (no such attempt)</summary>
    public GatewayCallbackOutcome Outcome { get; set; }

    /// <summary>
    /// The message, with everything that is not named above taken out first if it could be card or wallet data.
    /// </summary>
    public string? Payload { get; set; }
}
