using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>One line of an equivalence table. (FR-ACA-04, FR-EXM-21)</summary>
public class CourseEquivalence : AuditableEntity, IDraftLine
{
    public int CurriculumEquivalenceId { get; set; }

    public CurriculumEquivalence CurriculumEquivalence { get; set; } = null!;

    public int OldCurriculumCourseId { get; set; }

    public CurriculumCourse OldCurriculumCourse { get; set; } = null!;

    /// <summary>Null: no equivalent, so the course is examined in its old form.</summary>
    public int? NewCurriculumCourseId { get; set; }

    public CurriculumCourse? NewCurriculumCourse { get; set; }
}
