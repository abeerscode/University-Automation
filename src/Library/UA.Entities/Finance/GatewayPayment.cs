using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Finance.Enums;

namespace UA.Entities.Finance;

/// <summary>
/// One attempt to pay online. (FR-FIN-05, FR-FIN-08, FR-FIN-13, FR-FIN-17, SR-19, NFR-INT-01 to NFR-INT-06, ADR-0009)
/// </summary>
public class GatewayPayment : AuditableEntity
{
    public int LedgerAccountId { get; set; }

    public LedgerAccount LedgerAccount { get; set; } = null!;

    /// <summary>The adapter: Fake, Bkash. A new channel adds a value (Q-01)</summary>
    public PaymentGateway Gateway { get; set; }

    /// <summary>The number that we give to the gateway; random part, so nobody can guess another one.</summary>
    public string OrderNo { get; set; } = "";

    /// <summary>The sum of the chosen dues when the payment started.</summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Default 0: the charge of the gateway, shown to the payer before paying. Part of no due (FR-FIN-17)
    /// </summary>
    public decimal ServiceCharge { get; set; }

    /// <summary>Pending, Successful, Failed, Unconfirmed, Mismatch.</summary>
    public GatewayPaymentStatus Status { get; set; }

    /// <summary>From the gateway; identifies the payment (NFR-INT-02)</summary>
    public string? TransactionId { get; set; }

    /// <summary>What the gateway says was paid, without the service charge.</summary>
    public decimal? ReceivedAmount { get; set; }

    /// <summary>When the last status came.</summary>
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>
    /// When the job asks the gateway: 30 minutes after the start, then every 10 minutes for 24 hours (NFR-INT-03)
    /// </summary>
    public DateTimeOffset? NextCheckAt { get; set; }

    /// <summary>For the payer, with what to do.</summary>
    public string? FailureReason { get; set; }

    /// <summary>When the Accountant settled a mismatch or an unconfirmed payment.</summary>
    public DateTimeOffset? ResolvedAt { get; set; }

    public int? ResolvedBy { get; set; }

    public UserAccount? ResolvedByUser { get; set; }

    /// <summary>What was done.</summary>
    public string? Resolution { get; set; }

    public ICollection<GatewayPaymentDue> Dues { get; } = [];
}
