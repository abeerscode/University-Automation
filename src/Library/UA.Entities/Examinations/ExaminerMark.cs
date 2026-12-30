using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Examinations;

/// <summary>
/// The mark that one examiner gives to one script or viva voce. (FR-EXM-13, FR-EXM-14, BR-18, BR-19, BR-31, BR-43)
/// </summary>
public class ExaminerMark : AuditableEntity
{
    public int ExamEntryCourseId { get; set; }

    public ExamEntryCourse ExamEntryCourse { get; set; } = null!;

    /// <summary>Who marked, as which examiner and for which part.</summary>
    public int ExamDutyId { get; set; }

    public ExamDuty ExamDuty { get; set; } = null!;

    /// <summary>
    /// SemesterFinal; FinalLabTest or VivaVoce for a retake of a sessional course (BR-19) and for a viva voce course.
    /// </summary>
    public MarkComponentType ComponentType { get; set; }

    /// <summary>A whole number (BR-18)</summary>
    public decimal Marks { get; set; }

    /// <summary>Null: a draft that only this examiner sees. Once set, the row never changes.</summary>
    public DateTimeOffset? SubmittedAt { get; set; }

    /// <summary>The mark that this one replaces after a query or a re-scrutiny.</summary>
    public int? SupersedesId { get; set; }

    public ExaminerMark? Supersedes { get; set; }

    /// <summary>0 once replaced. Denormalized: versioning pattern (BR-42)</summary>
    public bool IsCurrent { get; set; } = true;

    /// <summary>Required with SupersedesId.</summary>
    public string? ChangeReason { get; set; }
}
