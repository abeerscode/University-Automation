using UA.Entities.Academics.Enums;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>A date of the academic calendar, the only source of dates for every module. (FR-ACA-05, SR-05, BR-09, BR-29, BR-32 to BR-34)</summary>
public class CalendarEvent : AuditableEntity
{
    public int AcademicTermId { get; set; }

    public AcademicTerm AcademicTerm { get; set; } = null!;

    public CalendarEventType EventType { get; set; }

    public DateOnly StartDate { get; set; }

    /// <summary>The last day; the same as the start for a single day.</summary>
    public DateOnly EndDate { get; set; }

    /// <summary>The name of a holiday; null for the other types.</summary>
    public string? Title { get; set; }

    /// <summary>Set when a holiday is called off; the row stays.</summary>
    public DateTimeOffset? CancelledAt { get; set; }
}
