using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Finance.Enums;

namespace UA.Entities.Finance;

/// <summary>A full or half free-studentship for one semester. (FR-FIN-15, BR-40, BR-41)</summary>
public class Waiver : AuditableEntity
{
    public int LedgerAccountId { get; set; }

    public LedgerAccount LedgerAccount { get; set; } = null!;

    public int AcademicTermId { get; set; }

    public AcademicTerm AcademicTerm { get; set; } = null!;

    /// <summary>Full, Half.</summary>
    public WaiverShare Share { get; set; }

    /// <summary>Type WAIV.</summary>
    public int ApprovalRecordId { get; set; }

    public ApprovalRecord ApprovalRecord { get; set; } = null!;

    /// <summary>
    /// Composite key with LedgerAccountId: the semester fee that it reduces. Null while the decision came before the due.
    /// </summary>
    public int? DueId { get; set; }

    public Due? Due { get; set; }

    /// <summary>Denormalized: the reduction, fixed when it is applied (FR-FIN-11)</summary>
    public decimal? Amount { get; set; }

    /// <summary>Entered by mistake, or taken back by a new decision.</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    public string? RevocationReason { get; set; }

    /// <summary>Type WAIV; required when a new decision takes it back, not for a typing mistake (BR-41)</summary>
    public int? RevocationApprovalRecordId { get; set; }

    public ApprovalRecord? RevocationApprovalRecord { get; set; }
}
