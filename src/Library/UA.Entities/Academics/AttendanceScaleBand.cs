using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>One band of a scale. (FR-ACA-15, BR-12)</summary>
public class AttendanceScaleBand : AuditableEntity
{
    public int AttendanceScaleId { get; set; }

    public AttendanceScale AttendanceScale { get; set; } = null!;

    /// <summary>Percentage, included. The band ends below the next higher bound, so no upper bound is stored.</summary>
    public decimal LowerBound { get; set; }

    /// <summary>Out of MaximumMarks.</summary>
    public decimal Marks { get; set; }
}
