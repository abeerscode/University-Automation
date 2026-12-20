using UA.Entities.Academics;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The person, role and department that an order names. (BR-41, BR-43, FR-SEC-04, FR-SEC-05, Q-10)</summary>
public class ApprovalRecordRole : AuditableEntity
{
    public int ApprovalRecordId { get; set; }

    public ApprovalRecord ApprovalRecord { get; set; } = null!;

    public int UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;

    public int RoleId { get; set; }

    public Role Role { get; set; } = null!;

    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }
}
