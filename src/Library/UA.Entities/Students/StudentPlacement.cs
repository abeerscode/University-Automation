using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Students.Enums;

namespace UA.Entities.Students;

/// <summary>A section, and so a batch, that a student has belonged to. Never changed or deleted. (FR-STU-05, FR-STU-06, BR-03, BR-24, BR-42)</summary>
public class StudentPlacement : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    public int SectionId { get; set; }

    public Section Section { get; set; } = null!;

    public PlacementCause Cause { get; set; }

    /// <summary>First day in this section; it ends the day before the next placement starts.</summary>
    public DateOnly StartDate { get; set; }

    public string? Reason { get; set; }

    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>A row with a wrong date that this one replaces, with the same section and cause.</summary>
    public int? CorrectsId { get; set; }

    public StudentPlacement? Corrects { get; set; }
}
