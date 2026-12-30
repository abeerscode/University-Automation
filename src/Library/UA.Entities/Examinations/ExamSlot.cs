using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>A date and time at which papers are sat. (FR-EXM-06, FR-EXM-07, BR-29, BR-34)</summary>
public class ExamSlot : AuditableEntity
{
    public int ExamEventId { get; set; }

    public ExamEvent ExamEvent { get; set; } = null!;

    public DateOnly ExamDate { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    /// <summary>1: on a make-up day after the examination period.</summary>
    public bool IsMakeUp { get; set; }

    /// <summary>An empty slot of an earlier plan.</summary>
    public DateTimeOffset? CancelledAt { get; set; }

    public ICollection<ExamSitting> Sittings { get; } = [];

    public ICollection<ExamHall> Halls { get; } = [];
}
