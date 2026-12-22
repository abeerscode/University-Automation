using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Faculty.Enums;

namespace UA.Entities.Faculty;

/// <summary>A change of the status of an employee. Never changed or deleted. (FR-FAC-09, FR-FAC-04, BR-42)</summary>
public class EmployeeStatusHistory : AuditableEntity
{
    public int EmployeeId { get; set; }

    public Employee Employee { get; set; } = null!;

    /// <summary>Null for the first row, made with the profile.</summary>
    public EmployeeStatus? OldStatus { get; set; }

    public EmployeeStatus NewStatus { get; set; }

    public DateOnly EffectiveDate { get; set; }

    public string? Reason { get; set; }

    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>A row with a wrong date that this one replaces, with the same two statuses.</summary>
    public int? CorrectsId { get; set; }

    public EmployeeStatusHistory? Corrects { get; set; }
}
