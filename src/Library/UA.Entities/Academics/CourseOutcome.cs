using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>A course outcome of a course in a curriculum version. (FR-ACA-03, FR-EXM-28)</summary>
public class CourseOutcome : AuditableEntity, IDraftLine
{
    public int CurriculumCourseId { get; set; }

    public CurriculumCourse CurriculumCourse { get; set; } = null!;

    public byte OutcomeNo { get; set; }

    public string Description { get; set; } = "";

    public bool IsActive { get; set; } = true;
}
