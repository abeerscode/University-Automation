using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>A course sat in a slot. (FR-EXM-06, FR-EXM-07, BR-29, BR-34)</summary>
public class ExamSitting : AuditableEntity
{
    /// <summary>Composite key with ExamEventId.</summary>
    public int ExamSlotId { get; set; }

    public ExamSlot ExamSlot { get; set; } = null!;

    /// <summary>Composite key with ExamEventId.</summary>
    public int ExamCourseId { get; set; }

    public ExamCourse ExamCourse { get; set; } = null!;

    /// <summary>Denormalized: part of both composite keys, so that slot and course are of one event.</summary>
    public int ExamEventId { get; set; }

    /// <summary>Denormalized: repeats the slot, for the unique index "one ordinary sitting per course".</summary>
    public bool IsMakeUp { get; set; }

    /// <summary>No longer in the plan.</summary>
    public DateTimeOffset? CancelledAt { get; set; }
}
