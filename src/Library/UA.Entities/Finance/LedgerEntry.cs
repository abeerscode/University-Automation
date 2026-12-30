using UA.Entities.Common;
using UA.Entities.Finance.Enums;

namespace UA.Entities.Finance;

/// <summary>One line of a ledger. (FR-FIN-09, FR-FIN-11, FR-FIN-12, BR-42)</summary>
public class LedgerEntry : AuditableEntity
{
    public int LedgerAccountId { get; set; }

    public LedgerAccount LedgerAccount { get; set; } = null!;

    /// <summary>See the table below.</summary>
    public LedgerEntryType EntryType { get; set; }

    public DateOnly EntryDate { get; set; }

    /// <summary>What the person owes grows with a positive amount and shrinks with a negative one.</summary>
    public decimal Amount { get; set; }

    /// <summary>Each of the four with LedgerAccountId as a composite key; exactly one is set.</summary>
    public int? DueId { get; set; }

    public Due? Due { get; set; }

    public int? PaymentId { get; set; }

    public Payment? Payment { get; set; }

    public int? WaiverId { get; set; }

    public Waiver? Waiver { get; set; }

    public int? RefundId { get; set; }

    public Refund? Refund { get; set; }

    /// <summary>Composite key with LedgerAccountId: the line that this one takes back, in whole or in part.</summary>
    public int? ReversesId { get; set; }

    public LedgerEntry? Reverses { get; set; }

    /// <summary>Required with ReversesId.</summary>
    public string? Reason { get; set; }
}
