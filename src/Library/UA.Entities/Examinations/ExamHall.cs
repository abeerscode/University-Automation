using UA.Entities.Academics;
using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>A room used in a slot. (FR-EXM-08 to FR-EXM-10, SR-02)</summary>
public class ExamHall : AuditableEntity
{
    public int ExamSlotId { get; set; }

    public ExamSlot ExamSlot { get; set; } = null!;

    /// <summary>A room with seat rows and columns.</summary>
    public int RoomId { get; set; }

    public Room Room { get; set; } = null!;

    /// <summary>
    /// Denormalized: the room as it was, because a printed plan must stay readable when the room changes (FR-EXM-08)
    /// </summary>
    public byte SeatRows { get; set; }

    /// <summary>The same.</summary>
    public byte SeatColumns { get; set; }

    /// <summary>The hall is no longer used in this slot.</summary>
    public DateTimeOffset? ReleasedAt { get; set; }

    public ICollection<InvigilationDuty> Invigilators { get; } = [];

    public ICollection<SeatAllocation> Seats { get; } = [];
}
