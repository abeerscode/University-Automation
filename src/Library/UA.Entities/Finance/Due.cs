using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Finance.Enums;

namespace UA.Entities.Finance;

/// <summary>
/// An amount that somebody owes. (FR-FIN-02 to FR-FIN-04, FR-FIN-08, FR-FIN-10, FR-FIN-14, FR-SEC-14, BR-37, BR-39)
/// </summary>
public class Due : AuditableEntity
{
    public int LedgerAccountId { get; set; }

    public LedgerAccount LedgerAccount { get; set; } = null!;

    public int FeeTypeId { get; set; }

    public FeeType FeeType { get; set; } = null!;

    /// <summary>The semester it belongs to; null for a request, an application or an opening balance.</summary>
    public int? AcademicTermId { get; set; }

    public AcademicTerm? AcademicTerm { get; set; }

    /// <summary>What the student reads, for example "Retake fee, CSE 2101".</summary>
    public string Description { get; set; } = "";

    /// <summary>
    /// Denormalized: the sum of its lines, fixed when the due is made, because a due never changes (FR-FIN-11)
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>The last day to pay.</summary>
    public DateOnly DueDate { get; set; }

    /// <summary>
    /// Open, Settled, Cancelled. Denormalized: follows from the ledger, but the registration, the admit card and the
    /// clearance check it at every request (FR-FIN-10)
    /// </summary>
    public DueStatus Status { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    public string? CancellationReason { get; set; }

    /// <summary>Set for an opening balance (FR-SEC-14)</summary>
    public int? ImportBatchId { get; set; }

    public ImportBatch? ImportBatch { get; set; }

    public ICollection<DueLine> Lines { get; } = [];

    public ICollection<Waiver> Waivers { get; } = [];

    public ICollection<PaymentAllocation> Allocations { get; } = [];
}
