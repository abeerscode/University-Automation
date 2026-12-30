using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Finance.Enums;

namespace UA.Entities.Finance;

/// <summary>Money that goes back to a person. (FR-FIN-12, FR-ADM-17, FR-ADM-18, BR-40, BR-41)</summary>
public class Refund : AuditableEntity
{
    /// <summary>Composite key with LedgerAccountId: the payment that is returned, in whole or in part.</summary>
    public int PaymentId { get; set; }

    public Payment Payment { get; set; } = null!;

    /// <summary>Denormalized: part of the composite key; the ledger page reads it.</summary>
    public int LedgerAccountId { get; set; }

    public decimal Amount { get; set; }

    public string Reason { get; set; } = "";

    /// <summary>BankTransfer, MobileBanking, Cheque, Gateway.</summary>
    public RefundMethod Method { get; set; }

    /// <summary>Where the money goes; shown only to the Accountant.</summary>
    public string AccountReference { get; set; } = "";

    /// <summary>Type REF.</summary>
    public int ApprovalRecordId { get; set; }

    public ApprovalRecord ApprovalRecord { get; set; } = null!;

    /// <summary>RefundPending, Refunded, Cancelled.</summary>
    public RefundStatus Status { get; set; }

    /// <summary>From the bank or the gateway; recording it makes the refund Refunded.</summary>
    public string? TransferReference { get; set; }

    public DateOnly? RefundedOn { get; set; }

    /// <summary>The transfer could not be made; the ledger line is taken back.</summary>
    public string? CancellationReason { get; set; }
}
