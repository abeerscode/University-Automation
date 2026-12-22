using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>A program educational objective of a curriculum version. (FR-ACA-03)</summary>
public class ProgramObjective : AuditableEntity, IDraftLine
{
    public int CurriculumVersionId { get; set; }

    public CurriculumVersion CurriculumVersion { get; set; } = null!;

    public byte ObjectiveNo { get; set; }

    public string Description { get; set; } = "";

    public bool IsActive { get; set; } = true;
}
