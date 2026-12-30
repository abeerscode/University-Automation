using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>The Examination Committee of a batch in a semester. (FR-EXM-02, FR-EXM-16, BR-30)</summary>
public class ExamCommittee : AuditableEntity
{
    /// <summary>The department follows from it.</summary>
    public int BatchId { get; set; }

    public Batch Batch { get; set; } = null!;

    /// <summary>The year and semester of the batch follow from the two.</summary>
    public int AcademicTermId { get; set; }

    public AcademicTerm AcademicTerm { get; set; } = null!;

    /// <summary>Type COMM, recommended by the Academic Committee of the department.</summary>
    public int ApprovalRecordId { get; set; }

    public ApprovalRecord ApprovalRecord { get; set; } = null!;

    public ICollection<ExamCommitteeMember> Members { get; } = [];

    public ICollection<ExamDuty> Duties { get; } = [];

    public ICollection<ExamCourse> Courses { get; } = [];
}
