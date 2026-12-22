using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>A course to pass before another one. (FR-ACA-02, BR-08)</summary>
public class CoursePrerequisite : AuditableEntity, IDraftLine
{
    public int CurriculumCourseId { get; set; }

    public CurriculumCourse CurriculumCourse { get; set; } = null!;

    public int RequiredCurriculumCourseId { get; set; }

    public CurriculumCourse RequiredCurriculumCourse { get; set; } = null!;
}
