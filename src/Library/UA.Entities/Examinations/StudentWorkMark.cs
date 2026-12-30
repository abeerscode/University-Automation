using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Examinations;

/// <summary>The mark of one of these persons. (FR-EXM-14, BR-15, BR-43)</summary>
public class StudentWorkMark : AuditableEntity
{
    /// <summary>The attempt that is graded.</summary>
    public int ExamEntryCourseId { get; set; }

    public ExamEntryCourse ExamEntryCourse { get; set; } = null!;

    /// <summary>The Facade checks the student.</summary>
    public int StudentWorkDutyId { get; set; }

    public StudentWorkDuty StudentWorkDuty { get; set; } = null!;

    /// <summary>Report, Presentation.</summary>
    public MarkComponentType ComponentType { get; set; }

    /// <summary>A whole number.</summary>
    public decimal Marks { get; set; }

    /// <summary>As in exm.ExaminerMark.</summary>
    public DateTimeOffset? SubmittedAt { get; set; }

    /// <summary>The same.</summary>
    public int? SupersedesId { get; set; }

    public StudentWorkMark? Supersedes { get; set; }

    /// <summary>The same.</summary>
    public bool IsCurrent { get; set; } = true;

    /// <summary>The same.</summary>
    public string? ChangeReason { get; set; }
}
