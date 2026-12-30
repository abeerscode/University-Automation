using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>
/// One course of a registration, which is the student's place in the class list. (FR-ACA-08, FR-ACA-12, FR-FAC-07, BR-09,
/// Section 12.1)
/// </summary>
public class RegistrationCourse : AuditableEntity
{
    /// <summary>Composite key with AcademicTermId.</summary>
    public int RegistrationId { get; set; }

    public Registration Registration { get; set; } = null!;

    /// <summary>
    /// Denormalized: part of both composite keys, so that a registration lists only offerings of its own semester.
    /// </summary>
    public int AcademicTermId { get; set; }

    /// <summary>Composite key with AcademicTermId.</summary>
    public int OfferingId { get; set; }

    public Offering Offering { get; set; } = null!;

    /// <summary>The offering was cancelled (Q-39), or the student moved to another section.</summary>
    public DateTimeOffset? RemovedAt { get; set; }

    public string? RemovalReason { get; set; }

    public ICollection<AttendanceRecord> AttendanceRecords { get; } = [];
}
