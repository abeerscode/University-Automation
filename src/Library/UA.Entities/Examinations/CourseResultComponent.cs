using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Examinations;

/// <summary>The marks per component behind a version. (FR-EXM-15, FR-EXM-25, BR-19, BR-20, NFR-DAT-02)</summary>
public class CourseResultComponent : AuditableEntity
{
    public int CourseResultId { get; set; }

    public CourseResult CourseResult { get; set; } = null!;

    /// <summary>The values of exm.MarkSchemeComponent.</summary>
    public MarkComponentType ComponentType { get; set; }

    /// <summary>Denormalized: as published.</summary>
    public decimal MaxMarks { get; set; }

    /// <summary>Denormalized: as published. A retake reads the carried in-course marks here.</summary>
    public decimal Marks { get; set; }
}
