using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>One curriculum of a program, fixed for the batches admitted under it. (FR-ACA-02, BR-05, BR-41, FR-SEC-14)</summary>
public class CurriculumVersion : AuditableEntity
{
    public int ProgramId { get; set; }

    public Program Program { get; set; } = null!;

    public int VersionNo { get; set; }

    /// <summary>The first admission year that follows it.</summary>
    public short EffectiveFromYear { get; set; }

    public CurriculumStatus Status { get; set; } = CurriculumStatus.Draft;

    /// <summary>The decision of the Academic Council, type CUR; required once Approved.</summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    public int? SupersedesId { get; set; }

    public CurriculumVersion? Supersedes { get; set; }

    public string? WithdrawalReason { get; set; }

    public int? ImportBatchId { get; set; }

    public ImportBatch? ImportBatch { get; set; }

    public ICollection<CurriculumCourse> Courses { get; } = [];
}
