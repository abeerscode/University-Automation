using UA.Entities.Academics.Enums;
using UA.Entities.Common;
using UA.Entities.Finance;

namespace UA.Entities.Academics;

/// <summary>
/// The standing of a student, fixed at the attendance lock. (FR-ACA-14, BR-11, FR-STU-09, SR-08, NFR-DAT-02)
/// </summary>
public class AttendanceStanding : AuditableEntity
{
    public int RegistrationId { get; set; }

    public Registration Registration { get; set; } = null!;

    /// <summary>Denormalized: fixed at the lock (FR-ACA-14). Null when no class counted in any course.</summary>
    public decimal? AveragePercent { get; set; }

    /// <summary>
    /// Collegiate, NonCollegiate, DisCollegiate, NotApplicable (no average: for example a semester with only a project,
    /// an internship or a viva voce). Denormalized, as above.
    /// </summary>
    public AttendanceStandingType Standing { get; set; }

    /// <summary>Denormalized: the parameter as it was in this semester (SR-03)</summary>
    public decimal CollegiateThreshold { get; set; }

    /// <summary>As above.</summary>
    public decimal DisCollegiateThreshold { get; set; }

    public DateTimeOffset FixedAt { get; set; }

    /// <summary>FIN1: the non-collegiate fine.</summary>
    public int? FineDueId { get; set; }

    public Due? FineDue { get; set; }

    public ICollection<CourseAttendance> Courses { get; } = [];
}
