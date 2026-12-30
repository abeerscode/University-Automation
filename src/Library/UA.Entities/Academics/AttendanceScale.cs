using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>The versions of the attendance marks scale of a department. (FR-ACA-15, BR-12, SR-03, Section 13)</summary>
public class AttendanceScale : AuditableEntity
{
    public int DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    /// <summary>1, 2, 3 ... per department.</summary>
    public int VersionNo { get; set; }

    /// <summary>1 January or 1 July: a change applies from the next semester.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>10. A component with another maximum scales the marks of the bands to it (BR-12)</summary>
    public decimal MaximumMarks { get; set; }

    /// <summary>A version with the same EffectiveFrom that this one replaces before it takes effect.</summary>
    public int? SupersedesId { get; set; }

    public AttendanceScale? Supersedes { get; set; }

    /// <summary>
    /// 0 once replaced in that way. Denormalized: needed for the filtered unique index (versioning pattern)
    /// </summary>
    public bool IsCurrent { get; set; } = true;

    /// <summary>The paper decision, where there is one.</summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>Required after version 1; the Facade checks this.</summary>
    public string? Reason { get; set; }

    public ICollection<AttendanceScaleBand> Bands { get; } = [];
}
