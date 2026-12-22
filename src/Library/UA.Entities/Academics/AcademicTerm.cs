using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>One semester of the university: 1 January to 30 June, or 1 July to 31 December. (FR-ACA-05, SR-05, BR-02)</summary>
public class AcademicTerm : AuditableEntity
{
    public short CalendarYear { get; set; }

    public byte SemesterNo { get; set; }

    /// <summary>Null while the Registrar prepares the calendar.</summary>
    public DateTimeOffset? PublishedAt { get; set; }

    public ICollection<CalendarEvent> Events { get; } = [];
}
