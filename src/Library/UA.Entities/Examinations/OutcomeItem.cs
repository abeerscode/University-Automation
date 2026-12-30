using UA.Entities.Academics;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Examinations;

/// <summary>A test, component or question of the final paper that is mapped to a course outcome. (FR-EXM-28)</summary>
public class OutcomeItem : AuditableEntity
{
    public int OfferingId { get; set; }

    public Offering Offering { get; set; } = null!;

    /// <summary>Of the course of the offering; the Facade checks this.</summary>
    public int CourseOutcomeId { get; set; }

    public CourseOutcome CourseOutcome { get; set; } = null!;

    /// <summary>The values of exm.MarkSchemeComponent, except Attendance.</summary>
    public MarkComponentType ComponentType { get; set; }

    /// <summary>One test, whose marks exist already.</summary>
    public int? InCourseAssessmentId { get; set; }

    public InCourseAssessment? InCourseAssessment { get; set; }

    /// <summary>A question of the final paper, for example 3(b)</summary>
    public string? QuestionLabel { get; set; }

    public decimal MaxMarks { get; set; }

    /// <summary>Default 1; off instead of removed.</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<OutcomeItemMark> Marks { get; } = [];
}
