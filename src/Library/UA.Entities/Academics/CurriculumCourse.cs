using UA.Entities.Academics.Enums;
using UA.Entities.Common;
using UA.Entities.Examinations;

namespace UA.Entities.Academics;

/// <summary>A course as one curriculum version defines it, in its year and semester. (FR-ACA-02, BR-05 to BR-07, FR-EXM-17)</summary>
public class CurriculumCourse : AuditableEntity, IDraftLine
{
    public int CurriculumVersionId { get; set; }

    public CurriculumVersion CurriculumVersion { get; set; } = null!;

    public int CourseId { get; set; }

    public Course Course { get; set; } = null!;

    public byte YearNo { get; set; }

    public byte SemesterNo { get; set; }

    /// <summary>2: a project or thesis that starts in this semester and is graded in the next.</summary>
    public byte DurationSemesters { get; set; } = 1;

    public string Title { get; set; } = "";

    public decimal Credits { get; set; }

    /// <summary>Repeats the type of the mark scheme (BR-07); the composite key keeps the two equal.</summary>
    public CourseType CourseType { get; set; }

    public int MarkSchemeId { get; set; }

    public MarkScheme MarkScheme { get; set; } = null!;

    public ICollection<CoursePrerequisite> Prerequisites { get; } = [];
}
