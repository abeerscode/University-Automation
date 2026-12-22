using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>A program outcome of a curriculum version. (FR-ACA-03, FR-ACA-19)</summary>
public class ProgramOutcome : AuditableEntity, IDraftLine
{
    public int CurriculumVersionId { get; set; }

    public CurriculumVersion CurriculumVersion { get; set; } = null!;

    public byte OutcomeNo { get; set; }

    public string Title { get; set; } = "";

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}
