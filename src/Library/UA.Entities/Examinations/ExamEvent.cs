using UA.Entities.Academics;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Examinations;

/// <summary>A semester-final or special examination. (FR-EXM-01, FR-EXM-06, FR-EXM-08, FR-EXM-20, BR-21, BR-29)</summary>
public class ExamEvent : AuditableEntity
{
    /// <summary>For a special examination: the Year 4, Semester 2 term whose results it follows.</summary>
    public int AcademicTermId { get; set; }

    public AcademicTerm AcademicTerm { get; set; } = null!;

    /// <summary>SemesterFinal, Special.</summary>
    public ExamEventType EventType { get; set; }

    /// <summary>For example "Semester final, July to December 2026".</summary>
    public string Name { get; set; } = "";

    /// <summary>Null: the routine is a draft that only the examination office sees.</summary>
    public DateTimeOffset? RoutinePublishedAt { get; set; }

    /// <summary>The same for the seat plan.</summary>
    public DateTimeOffset? SeatPlanPublishedAt { get; set; }

    /// <summary>An event created by mistake; only while nobody has submitted a form.</summary>
    public DateTimeOffset? CancelledAt { get; set; }

    public string? CancellationReason { get; set; }

    public ICollection<ExamCourse> Courses { get; } = [];

    public ICollection<ExamSlot> Slots { get; } = [];
}
