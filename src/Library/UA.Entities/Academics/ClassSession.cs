using UA.Entities.Academics.Enums;
using UA.Entities.Common;
using UA.Entities.Faculty;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Entities.Academics;

/// <summary>One class on one day: held, cancelled or planned as a make-up. (FR-ACA-12, BR-10, UR-16)</summary>
public class ClassSession : AuditableEntity
{
    public int OfferingId { get; set; }

    public Offering Offering { get; set; } = null!;

    /// <summary>Composite key with OfferingId. Null for a make-up class.</summary>
    public int? RoutineSlotId { get; set; }

    public RoutineSlot? RoutineSlot { get; set; }

    /// <summary>Composite key with OfferingId: the cancelled class that this one replaces, where there is one.</summary>
    public int? MakesUpForId { get; set; }

    public ClassSession? MakesUpFor { get; set; }

    public DateOnly ClassDate { get; set; }

    /// <summary>From the slot, or chosen for a make-up. Kept because a make-up class has no slot.</summary>
    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public int RoomId { get; set; }

    public Room Room { get; set; } = null!;

    /// <summary>Who holds the class (Q-47)</summary>
    public int FacultyId { get; set; }

    public FacultyMember Faculty { get; set; } = null!;

    /// <summary>Planned (only a make-up class), Held, Cancelled.</summary>
    public ClassStatus Status { get; set; }

    public string? CancellationReason { get; set; }

    /// <summary>When the class was first saved as Held or Cancelled. The 3 days count from here (open point 3)</summary>
    public DateTimeOffset? RecordedAt { get; set; }

    public ICollection<AttendanceRecord> Records { get; } = [];

    public ICollection<ClassSessionCorrection> Corrections { get; } = [];
}
