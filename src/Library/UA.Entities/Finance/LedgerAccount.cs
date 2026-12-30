using UA.Entities.Common;
using UA.Entities.Students;

namespace UA.Entities.Finance;

/// <summary>The ledger of one person. (FR-FIN-09)</summary>
public class LedgerAccount : AuditableEntity
{
    /// <summary>Null only for an applicant (ADM1)</summary>
    public string? StudentId { get; set; }

    public Student? Student { get; set; }

    public ICollection<Due> Dues { get; } = [];

    public ICollection<LedgerEntry> Entries { get; } = [];

    public ICollection<Payment> Payments { get; } = [];
}
