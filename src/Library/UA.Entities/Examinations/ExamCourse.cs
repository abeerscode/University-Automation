using UA.Entities.Academics;
using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>
/// A course that a committee examines in an event. (FR-EXM-03, FR-EXM-06, FR-EXM-14, FR-EXM-21, BR-22, BR-31)
/// </summary>
public class ExamCourse : AuditableEntity
{
    public int ExamEventId { get; set; }

    public ExamEvent ExamEvent { get; set; } = null!;

    /// <summary>Of the semester of the event; the Facade checks this.</summary>
    public int ExamCommitteeId { get; set; }

    public ExamCommittee ExamCommittee { get; set; } = null!;

    public int CurriculumCourseId { get; set; }

    public CurriculumCourse CurriculumCourse { get; set; } = null!;

    /// <summary>
    /// The maximum of the parts that are examined here. The same as that of the offerings, or for an old course the
    /// version of the first attempts.
    /// </summary>
    public int MarkSchemeVersionId { get; set; }

    public MarkSchemeVersion MarkSchemeVersion { get; set; } = null!;

    /// <summary>
    /// Default 0; 1: an old course without an equivalent, which only retake and improvement students sit (FR-EXM-21)
    /// </summary>
    public bool IsSeparatePaper { get; set; }

    /// <summary>Default 0; 1: Part A and Part B are set and examined apart (BR-31)</summary>
    public bool HasTwoParts { get; set; }

    /// <summary>Added by mistake; only while no student has entered for it.</summary>
    public DateTimeOffset? CancelledAt { get; set; }

    public ICollection<ExamDuty> Duties { get; } = [];

    public ICollection<ExamEntryCourse> Entries { get; } = [];

    public ICollection<ExamSitting> Sittings { get; } = [];
}
