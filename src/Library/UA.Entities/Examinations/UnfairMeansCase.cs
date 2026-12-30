using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>A report of unfair means and the decision on it. (FR-EXM-24, BR-35, BR-41)</summary>
public class UnfairMeansCase : AuditableEntity
{
    /// <summary>The student, course and event follow from it.</summary>
    public int ExamEntryCourseId { get; set; }

    public ExamEntryCourse ExamEntryCourse { get; set; } = null!;

    public DateOnly ReportedOn { get; set; }

    public string Description { get; set; } = "";

    /// <summary>The scanned report.</summary>
    public int? ReportDocumentId { get; set; }

    public UploadedDocument? ReportDocument { get; set; }

    /// <summary>
    /// Null: undecided. CourseCancelled, SemesterCancelled, SuspendedForPeriod, Expelled, NotProven (open point 1)
    /// </summary>
    public UnfairMeansEffect? Effect { get; set; }

    /// <summary>Type UFM: the decision of the Unfair Means Committee.</summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>The status that followed, for a suspension, an expulsion or a readmission.</summary>
    public int? StudentStatusHistoryId { get; set; }

    public StudentStatusHistory? StudentStatusHistory { get; set; }
}
