using UA.Entities.Academics;
using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>
/// A user holds the Registrar, Controller, Chairman or Accountant role for a date range, on a written order. (FR-
/// SEC-05, BR-41)
/// </summary>
public class ActingAppointment : AuditableEntity
{
    public int UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;

    public int RoleId { get; set; }

    public Role Role { get; set; } = null!;

    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public int ApprovalRecordId { get; set; }

    public ApprovalRecord ApprovalRecord { get; set; } = null!;

    public DateTimeOffset? RevokedAt { get; set; }

    public string? RevocationReason { get; set; }
}
