using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>The versions of the class periods of a department. (FR-ACA-11, SR-03 (class timing), BR-01)</summary>
public class ClassPeriodSet : AuditableEntity
{
    public int DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    /// <summary>1, 2, 3 ... per department.</summary>
    public int VersionNo { get; set; }

    /// <summary>1 January or 1 July: a change applies from the next semester.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>A version with the same EffectiveFrom that this one replaces before it takes effect.</summary>
    public int? SupersedesId { get; set; }

    public ClassPeriodSet? Supersedes { get; set; }

    /// <summary>
    /// 0 once replaced in that way. Denormalized: needed for the filtered unique index (versioning pattern)
    /// </summary>
    public bool IsCurrent { get; set; } = true;

    /// <summary>Required after version 1; the Facade checks this.</summary>
    public string? Reason { get; set; }

    public ICollection<ClassPeriod> Periods { get; } = [];
}
