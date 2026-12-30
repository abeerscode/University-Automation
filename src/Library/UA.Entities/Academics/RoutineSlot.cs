using UA.Entities.Common;
using UA.Entities.Faculty;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Entities.Academics;

/// <summary>
/// One weekly class: offering, teacher, room, day and time. (FR-ACA-11, FR-ACA-18, FR-ACA-12, Section 12.1)
/// </summary>
public class RoutineSlot : AuditableEntity
{
    /// <summary>Composite key with AcademicTermId.</summary>
    public int ClassRoutineId { get; set; }

    public ClassRoutine ClassRoutine { get; set; } = null!;

    /// <summary>
    /// Denormalized: part of both composite keys, so that a routine holds only offerings of its own semester.
    /// </summary>
    public int AcademicTermId { get; set; }

    /// <summary>Composite key with AcademicTermId.</summary>
    public int OfferingId { get; set; }

    public Offering Offering { get; set; } = null!;

    /// <summary>A teacher of this offering (FAC2)</summary>
    public int FacultyId { get; set; }

    public FacultyMember Faculty { get; set; } = null!;

    public int RoomId { get; set; }

    public Room Room { get; set; } = null!;

    /// <summary>Sunday to Saturday.</summary>
    public DayOfWeek DayOfWeek { get; set; }

    public int FirstPeriodId { get; set; }

    public ClassPeriod FirstPeriod { get; set; } = null!;

    /// <summary>The same as the first for a class of one period.</summary>
    public int LastPeriodId { get; set; }

    public ClassPeriod LastPeriod { get; set; } = null!;

    /// <summary>The first day it holds.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>The last day it holds; null: until the end of teaching.</summary>
    public DateOnly? EffectiveTo { get; set; }

    /// <summary>Taken out before it held for any class, so it counts for no day.</summary>
    public DateTimeOffset? CancelledAt { get; set; }
}
