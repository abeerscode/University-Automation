using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Students;

/// <summary>
/// The paper approval behind a change of the student record; the old and new values are in the audit log. Never changed or
/// deleted. (FR-STU-16, BR-41, SR-14)
/// </summary>
public class StudentRecordChange : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    public int ApprovalRecordId { get; set; }

    public ApprovalRecord ApprovalRecord { get; set; } = null!;

    public string Reason { get; set; } = "";
}
