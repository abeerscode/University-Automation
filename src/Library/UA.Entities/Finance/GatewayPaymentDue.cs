using UA.Entities.Common;

namespace UA.Entities.Finance;

/// <summary>The dues chosen for an online payment. (FR-FIN-08, NFR-INT-05)</summary>
public class GatewayPaymentDue : AuditableEntity
{
    /// <summary>Composite key with LedgerAccountId.</summary>
    public int GatewayPaymentId { get; set; }

    public GatewayPayment GatewayPayment { get; set; } = null!;

    /// <summary>Composite key with LedgerAccountId.</summary>
    public int DueId { get; set; }

    public Due Due { get; set; } = null!;

    /// <summary>
    /// Denormalized: part of both composite keys, so that nobody pays the due of another person by mistake.
    /// </summary>
    public int LedgerAccountId { get; set; }

    /// <summary>
    /// What was still to pay for this due. Denormalized: a waiver may change it before the money arrives.
    /// </summary>
    public decimal Amount { get; set; }
}
