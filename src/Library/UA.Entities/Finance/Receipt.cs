using UA.Entities.Common;

namespace UA.Entities.Finance;

/// <summary>The numbered receipt of a payment. (FR-FIN-07, Q-03 (receipts stay historically accurate))</summary>
public class Receipt : AuditableEntity
{
    public int PaymentId { get; set; }

    public Payment Payment { get; set; } = null!;

    /// <summary>R-YYYY-NNNNNN, counted per calendar year (open point 7)</summary>
    public string ReceiptNo { get; set; } = "";

    /// <summary>Denormalized: as printed; a later change of the name must not change an old receipt.</summary>
    public string PayerName { get; set; } = "";

    /// <summary>Denormalized: the student ID or application number, as printed.</summary>
    public string PayerReference { get; set; } = "";

    public ICollection<ReceiptLine> Lines { get; } = [];
}
