using UA.Entities.Common;
using UA.Entities.Faculty;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Entities.Examinations;

/// <summary>Who watches a hall in a slot. (FR-EXM-10, FR-FAC-07, FR-FAC-11)</summary>
public class InvigilationDuty : AuditableEntity
{
    /// <summary>Composite key with ExamSlotId.</summary>
    public int ExamHallId { get; set; }

    public ExamHall ExamHall { get; set; } = null!;

    /// <summary>Denormalized: part of the composite key, for the unique index "one hall per person and slot".</summary>
    public int ExamSlotId { get; set; }

    public int FacultyId { get; set; }

    public FacultyMember Faculty { get; set; } = null!;

    public DateTimeOffset AssignedAt { get; set; }

    /// <summary>Null: current.</summary>
    public DateTimeOffset? EndedAt { get; set; }

    public string? EndReason { get; set; }
}
