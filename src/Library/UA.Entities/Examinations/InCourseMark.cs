using UA.Entities.Common;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>The mark of a student in one assessment. (FR-EXM-12, BR-13, BR-14, BR-16)</summary>
public class InCourseMark : AuditableEntity
{
    public int InCourseAssessmentId { get; set; }

    public InCourseAssessment InCourseAssessment { get; set; } = null!;

    /// <summary>Registered for the offering; the Facade checks this.</summary>
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    /// <summary>Null when absent.</summary>
    public decimal? Marks { get; set; }

    /// <summary>1 counts as 0 (BR-16); in a final lab test or viva voce it gives F (BR-14)</summary>
    public bool IsAbsent { get; set; }

    /// <summary>Set when the mark comes from an approved make-up.</summary>
    public int? MakeUpTestId { get; set; }

    public MakeUpTest? MakeUpTest { get; set; }
}
