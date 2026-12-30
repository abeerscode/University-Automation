using UA.Entities.Common;
using UA.Entities.Finance;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>The exam entry form of a student for an event. (FR-EXM-04, FR-EXM-05, BR-22, BR-33, BR-37)</summary>
public class ExamEntryForm : AuditableEntity
{
    public int ExamEventId { get; set; }

    public ExamEvent ExamEvent { get; set; } = null!;

    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    public DateTimeOffset SubmittedAt { get; set; }

    /// <summary>
    /// In the late window. Denormalized: the calendar as it was on that day decided the late fine (BR-39)
    /// </summary>
    public bool IsLate { get; set; }

    /// <summary>FIN1. Null for a student with only retake courses left, or for a special examination.</summary>
    public int? ExamFeeDueId { get; set; }

    public Due? ExamFeeDue { get; set; }

    /// <summary>FIN1. Set when late.</summary>
    public int? LateFineDueId { get; set; }

    public Due? LateFineDue { get; set; }

    /// <summary>A readmission or withdrawal closes the form.</summary>
    public DateTimeOffset? CancelledAt { get; set; }

    public string? CancellationReason { get; set; }

    public ICollection<ExamEntryCourse> Courses { get; } = [];

    public ICollection<AdmitCard> AdmitCards { get; } = [];
}
