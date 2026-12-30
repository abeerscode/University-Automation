using UA.Entities.Academics;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Examinations;

/// <summary>One test, or one component marked as a whole, of an offering. (FR-EXM-12, BR-13, BR-14, BR-16)</summary>
public class InCourseAssessment : AuditableEntity
{
    public int OfferingId { get; set; }

    public Offering Offering { get; set; } = null!;

    /// <summary>
    /// ContinuousAssessment, LabPerformance, FinalLabTest, VivaVoce, Report, Presentation: what the course teacher marks
    /// in a theory or sessional course. A department may put any of them in its scheme (BR-14, FAC2). Reports and
    /// presentations of a project, thesis or internship are in StudentWorkMark.
    /// </summary>
    public MarkComponentType ComponentType { get; set; }

    /// <summary>1 to 4 for class tests; 1 for a component marked as a whole.</summary>
    public byte AssessmentNo { get; set; }

    /// <summary>ClassTest, MidSemesterTest, Assignment, WholeComponent (BR-13 allows one test to be replaced)</summary>
    public AssessmentKind Kind { get; set; }

    /// <summary>Null: planned. The 2 weeks for showing the result count from it.</summary>
    public DateOnly? HeldOn { get; set; }

    /// <summary>What the paper was marked out of; scaled to the component.</summary>
    public decimal MaxMarks { get; set; }

    /// <summary>Entered by mistake; only while it has no marks.</summary>
    public DateTimeOffset? CancelledAt { get; set; }

    public ICollection<InCourseMark> Marks { get; } = [];
}
