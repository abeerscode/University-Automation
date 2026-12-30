using UA.Entities.Common;
using UA.Entities.Finance.Enums;

namespace UA.Entities.Finance;

/// <summary>Money that the university received. (FR-FIN-05 to FR-FIN-08, FR-FIN-11, BR-39, BR-42)</summary>
public class Payment : AuditableEntity
{
    public int LedgerAccountId { get; set; }

    public LedgerAccount LedgerAccount { get; set; } = null!;

    /// <summary>Online, BankBooth.</summary>
    public PaymentChannel Channel { get; set; }

    /// <summary>Composite key with LedgerAccountId; for Online.</summary>
    public int? GatewayPaymentId { get; set; }

    public GatewayPayment? GatewayPayment { get; set; }

    /// <summary>For BankBooth.</summary>
    public string? BankSlipNumber { get; set; }

    public decimal Amount { get; set; }

    /// <summary>The day of the online payment or of the deposit.</summary>
    public DateOnly PaidOn { get; set; }

    /// <summary>The entry was wrong, for example on the wrong student (FR-FIN-11)</summary>
    public DateTimeOffset? ReversedAt { get; set; }

    public string? ReversalReason { get; set; }

    public ICollection<PaymentAllocation> Allocations { get; } = [];

    public ICollection<Refund> Refunds { get; } = [];
}
