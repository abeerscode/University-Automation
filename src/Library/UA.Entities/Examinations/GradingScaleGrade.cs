using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>One line of a scale. (FR-EXM-26, BR-18)</summary>
public class GradingScaleGrade : AuditableEntity
{
    public int GradingScaleId { get; set; }

    public GradingScale GradingScale { get; set; } = null!;

    /// <summary>A+, A, A-, B+, B, B-, C+, C, D, F.</summary>
    public string LetterGrade { get; set; } = "";

    public decimal GradePoint { get; set; }

    /// <summary>Included; the interval ends below the next higher bound, so no upper bound is stored.</summary>
    public decimal LowerBound { get; set; }
}
