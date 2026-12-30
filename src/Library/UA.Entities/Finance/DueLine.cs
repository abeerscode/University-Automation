using UA.Entities.Common;

namespace UA.Entities.Finance;

/// <summary>How the amount of a due was made up. (FR-FIN-01, FR-FIN-02, BR-37, NFR-DAT-02)</summary>
public class DueLine : AuditableEntity
{
    public int DueId { get; set; }

    public Due Due { get; set; } = null!;

    /// <summary>The rate that was used; its row never changes.</summary>
    public int FeeRateId { get; set; }

    public FeeRate FeeRate { get; set; } = null!;

    /// <summary>1, or the number of courses of a course type.</summary>
    public short Quantity { get; set; }
}
