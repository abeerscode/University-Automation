using UA.Entities.Academics.Enums;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>Whether a student was in a class. (FR-ACA-12, FR-ACA-14, BR-10)</summary>
public class AttendanceRecord : AuditableEntity
{
    /// <summary>Composite key with OfferingId.</summary>
    public int ClassSessionId { get; set; }

    public ClassSession ClassSession { get; set; } = null!;

    /// <summary>Composite key with OfferingId.</summary>
    public int RegistrationCourseId { get; set; }

    public RegistrationCourse RegistrationCourse { get; set; } = null!;

    /// <summary>
    /// Denormalized: part of both composite keys, so that only a student of the class list can be recorded.
    /// </summary>
    public int OfferingId { get; set; }

    /// <summary>Present, Absent, Late. Late counts as present.</summary>
    public AttendanceStatus Status { get; set; }
}
