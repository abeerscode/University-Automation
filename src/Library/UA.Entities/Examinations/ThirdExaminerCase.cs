using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>A script whose two marks differ too much. (FR-EXM-13, BR-31, Section 12.1)</summary>
public class ThirdExaminerCase : AuditableEntity
{
    public int ExamEntryCourseId { get; set; }

    public ExamEntryCourse ExamEntryCourse { get; set; } = null!;

    /// <summary>A or B, for a paper with two parts.</summary>
    public string? PaperPart { get; set; }

    /// <summary>The two marks that differed.</summary>
    public int FirstMarkId { get; set; }

    public ExaminerMark FirstMark { get; set; } = null!;

    public int SecondMarkId { get; set; }

    public ExaminerMark SecondMark { get; set; } = null!;

    /// <summary>The third examiner whom the chairman names; null: not named yet.</summary>
    public int? ExamDutyId { get; set; }

    public ExamDuty? ExamDuty { get; set; }

    /// <summary>The third mark is there, or a corrected mark ended the difference.</summary>
    public DateTimeOffset? ClosedAt { get; set; }
}
