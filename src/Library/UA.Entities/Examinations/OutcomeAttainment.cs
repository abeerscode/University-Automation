using UA.Entities.Academics;
using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>
/// The attainment of a course outcome in an offering, as computed after the publication. (FR-EXM-28, FR-ACA-19)
/// </summary>
public class OutcomeAttainment : AuditableEntity
{
    public int OfferingId { get; set; }

    public Offering Offering { get; set; } = null!;

    public int CourseOutcomeId { get; set; }

    public CourseOutcome CourseOutcome { get; set; } = null!;

    /// <summary>Denormalized: EXM.CoAttainmentTarget as it was (SR-03)</summary>
    public decimal TargetPercent { get; set; }

    /// <summary>Denormalized: evidence for the accreditation, kept as it was at the publication.</summary>
    public int StudentsCounted { get; set; }

    /// <summary>The same; the share is computed from the two.</summary>
    public int StudentsReached { get; set; }

    public DateTimeOffset ComputedAt { get; set; }
}
