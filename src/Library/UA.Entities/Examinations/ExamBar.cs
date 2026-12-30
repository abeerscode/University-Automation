using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>
/// A disciplinary decision that keeps a student out of examinations (the "eligibility hold" of Section 11.1). (FR-EXM-05,
/// BR-33, BR-41)
/// </summary>
public class ExamBar : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    public int ExamEventId { get; set; }

    public ExamEvent ExamEvent { get; set; } = null!;

    /// <summary>Shown to the student.</summary>
    public string Reason { get; set; } = "";

    /// <summary>Type UFM or ORD.</summary>
    public int ApprovalRecordId { get; set; }

    public ApprovalRecord ApprovalRecord { get; set; } = null!;

    /// <summary>Null: in force.</summary>
    public DateTimeOffset? LiftedAt { get; set; }

    public string? LiftReason { get; set; }

    public int? LiftApprovalRecordId { get; set; }

    public ApprovalRecord? LiftApprovalRecord { get; set; }
}
