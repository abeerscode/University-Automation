namespace UA.Entities.Finance.Enums;

/// <summary>The kinds of lines of a ledger (FR-FIN-09, FR-FIN-11).</summary>
public enum LedgerEntryType
{
    Due,
    Payment,
    Waiver,
    DueCancellation,
    PaymentReversal,
    WaiverReversal,
    Refund,
    RefundReversal
}
