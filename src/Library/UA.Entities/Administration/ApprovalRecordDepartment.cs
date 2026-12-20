using UA.Entities.Academics;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>A department that a decision of a university-level body names. (BR-41, FR-SEC-09, Q-11)</summary>
public class ApprovalRecordDepartment : AuditableEntity
{
    public int ApprovalRecordId { get; set; }

    public ApprovalRecord ApprovalRecord { get; set; } = null!;

    public int DepartmentId { get; set; }

    public Department Department { get; set; } = null!;
}
