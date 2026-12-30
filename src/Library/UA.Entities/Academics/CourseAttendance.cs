using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>
/// The attendance of a student in one course and its marks, fixed at the lock and passed to Examinations. (FR-ACA-14, FR-
/// ACA-15, BR-12, NFR-DAT-02)
/// </summary>
public class CourseAttendance : AuditableEntity
{
    /// <summary>
    /// Denormalized: also follows from the registration of the line; kept so that the courses of a standing are read
    /// directly. The Facade checks that both belong to the same registration.
    /// </summary>
    public int AttendanceStandingId { get; set; }

    public AttendanceStanding AttendanceStanding { get; set; } = null!;

    /// <summary>The current line of the course.</summary>
    public int RegistrationCourseId { get; set; }

    public RegistrationCourse RegistrationCourse { get; set; } = null!;

    /// <summary>Classes held for the student, without the excused ones. Denormalized: fixed at the lock.</summary>
    public short ClassesCounted { get; set; }

    /// <summary>Present or late. Denormalized, as above.</summary>
    public short ClassesAttended { get; set; }

    /// <summary>Denormalized, as above.</summary>
    public short ClassesExcused { get; set; }

    /// <summary>Denormalized, as above. Null when no class counted.</summary>
    public decimal? AttendancePercent { get; set; }

    /// <summary>The version used.</summary>
    public int AttendanceScaleId { get; set; }

    public AttendanceScale AttendanceScale { get; set; } = null!;

    /// <summary>Out of the maximum of the scale; Denormalized, as above. Null when no class counted.</summary>
    public decimal? Marks { get; set; }
}
