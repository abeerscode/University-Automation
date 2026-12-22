using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>A version of a mark scheme, so that a change never touches earlier semesters. (FR-EXM-11, SR-03, NFR-DAT-02)</summary>
public class MarkSchemeVersion : AuditableEntity
{
    public int MarkSchemeId { get; set; }

    public MarkScheme MarkScheme { get; set; } = null!;

    public int VersionNo { get; set; }

    /// <summary>1 January or 1 July: a change applies from the next semester.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>A version with the same start that this one replaces before it takes effect.</summary>
    public int? SupersedesId { get; set; }

    public MarkSchemeVersion? Supersedes { get; set; }

    /// <summary>0 once replaced before it took effect.</summary>
    public bool IsCurrent { get; set; } = true;

    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    public string? Reason { get; set; }

    public ICollection<MarkSchemeComponent> Components { get; } = [];
}
