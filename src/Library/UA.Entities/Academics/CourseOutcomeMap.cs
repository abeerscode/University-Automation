using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>How strongly a course outcome supports a program outcome, 1 to 3. (FR-ACA-03, FR-ACA-19)</summary>
public class CourseOutcomeMap : AuditableEntity, IDraftLine
{
    public int CourseOutcomeId { get; set; }

    public CourseOutcome CourseOutcome { get; set; } = null!;

    public int ProgramOutcomeId { get; set; }

    public ProgramOutcome ProgramOutcome { get; set; } = null!;

    public byte Strength { get; set; }

    public bool IsActive { get; set; } = true;
}
