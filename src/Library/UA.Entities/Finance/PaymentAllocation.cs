using UA.Entities.Common;

namespace UA.Entities.Finance;

/// <summary>Which dues a payment settled. (FR-FIN-08, FR-FIN-16)</summary>
public class PaymentAllocation : AuditableEntity
{
    /// <summary>Composite key with LedgerAccountId.</summary>
    public int PaymentId { get; set; }

    public Payment Payment { get; set; } = null!;

    /// <summary>Composite key with LedgerAccountId.</summary>
    public int DueId { get; set; }

    public Due Due { get; set; } = null!;

    /// <summary>Denormalized: part of both composite keys.</summary>
    public int LedgerAccountId { get; set; }

    /// <summary>All that was still to pay for the due (BR-39)</summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// The money no longer pays this due: the payment was reversed, the due cancelled, or a waiver reduced it.
    /// </summary>
    public DateTimeOffset? ReleasedAt { get; set; }

    public string? ReleaseReason { get; set; }
}
