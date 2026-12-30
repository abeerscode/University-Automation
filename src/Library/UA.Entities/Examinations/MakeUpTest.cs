using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>A request for a make-up test and its approval. (FR-EXM-12, BR-16, UR-20, UR-23, BR-43)</summary>
public class MakeUpTest : AuditableEntity
{
    /// <summary>The missed test; composite key with OfferingId.</summary>
    public int InCourseAssessmentId { get; set; }

    public InCourseAssessment InCourseAssessment { get; set; } = null!;

    /// <summary>Denormalized: for the unique index "one make-up per course".</summary>
    public int OfferingId { get; set; }

    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    /// <summary>Illness, Accident, Bereavement.</summary>
    public MakeUpCause Cause { get; set; }

    /// <summary>For example the medical certificate.</summary>
    public int? EvidenceDocumentId { get; set; }

    public UploadedDocument? EvidenceDocument { get; set; }

    /// <summary>Requested, Approved, Refused.</summary>
    public MakeUpTestStatus Status { get; set; }

    /// <summary>Type MKUP; required once Approved.</summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>The Chairman.</summary>
    public int? DecidedBy { get; set; }

    public UserAccount? DecidedByUser { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    /// <summary>Required when Refused.</summary>
    public string? DecisionReason { get; set; }
}
