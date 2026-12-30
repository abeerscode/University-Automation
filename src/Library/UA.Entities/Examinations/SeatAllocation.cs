using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>The seat of a student for one paper. (FR-EXM-08, FR-EXM-09)</summary>
public class SeatAllocation : AuditableEntity
{
    public int ExamEntryCourseId { get; set; }

    public ExamEntryCourse ExamEntryCourse { get; set; } = null!;

    /// <summary>
    /// Composite key with ExamSlotId. The ordinary or the make-up sitting; the Facade checks that it is the one of the
    /// entry.
    /// </summary>
    public int ExamSittingId { get; set; }

    public ExamSitting ExamSitting { get; set; } = null!;

    /// <summary>Denormalized: part of both composite keys, so that the hall and the paper are of one slot.</summary>
    public int ExamSlotId { get; set; }

    /// <summary>Composite key with ExamSlotId; null while the plan is made anew.</summary>
    public int? ExamHallId { get; set; }

    public ExamHall? ExamHall { get; set; }

    /// <summary>From 1.</summary>
    public byte? SeatRow { get; set; }

    /// <summary>From 1.</summary>
    public byte? SeatColumn { get; set; }
}
