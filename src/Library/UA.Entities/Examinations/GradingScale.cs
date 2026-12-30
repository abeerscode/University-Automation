using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>The versions of the grading scale of a department. (FR-EXM-26, BR-18, SR-03, Section 13)</summary>
public class GradingScale : AuditableEntity
{
    public int DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    /// <summary>1, 2, 3 ... per department.</summary>
    public int VersionNo { get; set; }

    /// <summary>1 January or 1 July: a change applies from the next semester.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>A version with the same EffectiveFrom that this one replaces before it takes effect.</summary>
    public int? SupersedesId { get; set; }

    public GradingScale? Supersedes { get; set; }

    /// <summary>
    /// 0 once replaced in that way. Denormalized: needed for the filtered unique index (SR-03, versioning pattern)
    /// </summary>
    public bool IsCurrent { get; set; } = true;

    /// <summary>The paper decision, where there is one.</summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>Required after version 1; the Facade checks this.</summary>
    public string? Reason { get; set; }

    public ICollection<GradingScaleGrade> Grades { get; } = [];
}
