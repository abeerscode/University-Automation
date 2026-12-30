using UA.Entities.Common;

namespace UA.Entities.Finance;

/// <summary>What the receipt says the money was for. (FR-FIN-07, Q-03)</summary>
public class ReceiptLine : AuditableEntity
{
    public int ReceiptId { get; set; }

    public Receipt Receipt { get; set; } = null!;

    public byte LineNo { get; set; }

    /// <summary>Denormalized: as printed, from the due; "Credit" for money that settled nothing.</summary>
    public string Description { get; set; } = "";

    /// <summary>
    /// Denormalized: as printed. The credit of the payment may be used later, and the receipt must not change.
    /// </summary>
    public decimal Amount { get; set; }
}
