using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Entities.Examinations;

/// <summary>Who belongs to a committee, in which seat, from when to when. (FR-EXM-02, BR-30, BR-42)</summary>
public class ExamCommitteeMember : AuditableEntity
{
    public int ExamCommitteeId { get; set; }

    public ExamCommittee ExamCommittee { get; set; } = null!;

    /// <summary>Chairman, Internal, External.</summary>
    public CommitteeRole MemberRole { get; set; }

    /// <summary>A teacher of this university; also an external member from another department.</summary>
    public int? FacultyId { get; set; }

    public FacultyMember? Faculty { get; set; }

    /// <summary>A member from another university; only for External.</summary>
    public int? ExternalExaminerId { get; set; }

    public ExternalExaminer? ExternalExaminer { get; set; }

    /// <summary>Denormalized: the rank when appointed, because the rank rules hold for that day (BR-30, FAC1)</summary>
    public Designation Designation { get; set; }

    /// <summary>Denormalized: the department or university when appointed, for the same reason.</summary>
    public string Affiliation { get; set; } = "";

    /// <summary>The member whose seat this one took.</summary>
    public int? ReplacesId { get; set; }

    public ExamCommitteeMember? Replaces { get; set; }

    /// <summary>
    /// Required for a replacement: the decision that names the new member. The first members have the approval of the
    /// committee.
    /// </summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    public DateTimeOffset AppointedAt { get; set; }

    /// <summary>Null: current.</summary>
    public DateTimeOffset? EndedAt { get; set; }

    /// <summary>ConflictOfInterest, Unavailable, EnteredByMistake.</summary>
    public CommitteeEndCause? EndCause { get; set; }

    public string? EndReason { get; set; }
}
