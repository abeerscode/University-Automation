using UA.Entities.Academics;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The roles a person holds, with the department where the role has one. (FR-SEC-03, FR-SEC-04, SR-04)</summary>
public class UserRole : AuditableEntity
{
    public int UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;

    public int RoleId { get; set; }

    public Role Role { get; set; } = null!;

    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public string? RevocationReason { get; set; }

    public int? ApprovalRecordRoleId { get; set; }

    public ApprovalRecordRole? ApprovalRecordRole { get; set; }
}
