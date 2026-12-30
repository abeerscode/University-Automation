using UA.Entities.Academics;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Finance;

namespace UA.Entities.Examinations;

/// <summary>
/// One attempt of a student at a course. (FR-EXM-04, FR-EXM-07, FR-EXM-09, FR-EXM-19 to FR-EXM-21, BR-17, BR-19 to BR-22,
/// BR-34)
/// </summary>
public class ExamEntryCourse : AuditableEntity
{
    /// <summary>Composite key with ExamEventId.</summary>
    public int ExamEntryFormId { get; set; }

    public ExamEntryForm ExamEntryForm { get; set; } = null!;

    /// <summary>Denormalized: part of both composite keys, so that a form lists only courses of its own event.</summary>
    public int ExamEventId { get; set; }

    /// <summary>
    /// Composite key with ExamEventId. The course as it is examined now; for a retake it may be the equivalent one.
    /// </summary>
    public int ExamCourseId { get; set; }

    public ExamCourse ExamCourse { get; set; } = null!;

    /// <summary>Regular, Retake, Improvement, Special.</summary>
    public ExamEntryType EntryType { get; set; }

    /// <summary>For Regular: whose in-course marks count.</summary>
    public int? OfferingId { get; set; }

    public Offering? Offering { get; set; }

    /// <summary>
    /// For the other types: the result to replace or improve, whose in-course marks carry forward (BR-19, BR-20)
    /// </summary>
    public int? EarlierResultId { get; set; }

    public CourseResult? EarlierResult { get; set; }

    /// <summary>
    /// Whose examiners mark the script: the own section, or for the others the one that the system chooses.
    /// </summary>
    public int? MarkingSectionId { get; set; }

    public Section? MarkingSection { get; set; }

    /// <summary>FIN1. The fee per retake, improvement or special-examination course (BR-37)</summary>
    public int? CourseFeeDueId { get; set; }

    public Due? CourseFeeDue { get; set; }

    /// <summary>
    /// Composite key with ExamCourseId, so it is a sitting of this course. Set when a clash moves this paper to a make-up
    /// day (BR-34); null: the ordinary sitting of the course.
    /// </summary>
    public int? MakeUpSittingId { get; set; }

    public ExamSitting? MakeUpSitting { get; set; }

    /// <summary>Null until the attendance sheet is recorded; 1 gives F (BR-17)</summary>
    public bool? IsAbsent { get; set; }

    public DateTimeOffset? AbsenceRecordedAt { get; set; }

    /// <summary>Taken off the form before the window closed.</summary>
    public DateTimeOffset? RemovedAt { get; set; }

    public ICollection<ExaminerMark> ExaminerMarks { get; } = [];

    public ICollection<StudentWorkMark> WorkMarks { get; } = [];
}
