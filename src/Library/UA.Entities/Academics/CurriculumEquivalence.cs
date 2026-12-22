using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>
/// The approved equivalence table from one curriculum version to another of the same program. (FR-ACA-04, UR-23, BR-24,
/// BR-41, BR-43)
/// </summary>
public class CurriculumEquivalence : AuditableEntity
{
    public int OldCurriculumVersionId { get; set; }

    public CurriculumVersion OldCurriculumVersion { get; set; } = null!;

    public int NewCurriculumVersionId { get; set; }

    public CurriculumVersion NewCurriculumVersion { get; set; } = null!;

    public int VersionNo { get; set; }

    public int? SupersedesId { get; set; }

    public CurriculumEquivalence? Supersedes { get; set; }

    public EquivalenceStatus Status { get; set; } = EquivalenceStatus.Draft;

    /// <summary>Type EQV; required once Approved.</summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>The Chairman.</summary>
    public int? ApprovedBy { get; set; }

    public DateTimeOffset? ApprovedAt { get; set; }

    public ICollection<CourseEquivalence> Lines { get; } = [];
}
