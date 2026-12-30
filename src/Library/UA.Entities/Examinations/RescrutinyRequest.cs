using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Finance;

namespace UA.Entities.Examinations;

/// <summary>A request for re-scrutiny and its outcome. (FR-EXM-23, BR-36, UR-13)</summary>
public class RescrutinyRequest : AuditableEntity
{
    /// <summary>The version that the student doubts.</summary>
    public int CourseResultId { get; set; }

    public CourseResult CourseResult { get; set; } = null!;

    /// <summary>Within EXM.RescrutinyWindowDays of the publication.</summary>
    public DateTimeOffset AppliedAt { get; set; }

    /// <summary>FIN1. The committee sees the request once it is paid.</summary>
    public int FeeDueId { get; set; }

    public Due FeeDue { get; set; } = null!;

    /// <summary>Null: open. Unchanged, Changed, Lapsed (not paid in time)</summary>
    public RescrutinyOutcome? Outcome { get; set; }

    /// <summary>What the committee found.</summary>
    public string? OutcomeNote { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    /// <summary>The corrected version, published by the Controller.</summary>
    public int? NewCourseResultId { get; set; }

    public CourseResult? NewCourseResult { get; set; }
}
