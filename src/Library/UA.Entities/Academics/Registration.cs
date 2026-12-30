using UA.Entities.Academics.Enums;
using UA.Entities.Common;
using UA.Entities.Finance;
using UA.Entities.Students;

namespace UA.Entities.Academics;

/// <summary>
/// The registration of a student for a semester. (FR-ACA-08, FR-ACA-09, FR-STU-04, BR-09, SR-07, SR-11)
/// </summary>
public class Registration : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    public int AcademicTermId { get; set; }

    public AcademicTerm AcademicTerm { get; set; } = null!;

    /// <summary>
    /// The section in this semester; the batch, the year and the curriculum follow from it. Kept here because the student
    /// may belong to another section in a later semester. A section change in the semester also changes it.
    /// </summary>
    public int SectionId { get; set; }

    public Section Section { get; set; } = null!;

    /// <summary>Provisional, Submitted, Confirmed, Cancelled.</summary>
    public RegistrationStatus Status { get; set; }

    /// <summary>When the student submitted it.</summary>
    public DateTimeOffset? SubmittedAt { get; set; }

    /// <summary>
    /// Default 0. Denormalized: the calendar as it was on that day decided the late fine (BR-39, FR-FIN-14)
    /// </summary>
    public bool IsLate { get; set; }

    public DateTimeOffset? ConfirmedAt { get; set; }

    /// <summary>Readmission, withdrawal, suspension or another status that ends the enrolment.</summary>
    public DateTimeOffset? CancelledAt { get; set; }

    public string? CancellationReason { get; set; }

    /// <summary>FIN1: the semester fee. Null when the rate is 0.</summary>
    public int? SemesterFeeDueId { get; set; }

    public Due? SemesterFeeDue { get; set; }

    /// <summary>FIN1: set when late.</summary>
    public int? LateFineDueId { get; set; }

    public Due? LateFineDue { get; set; }

    public ICollection<RegistrationCourse> Courses { get; } = [];

    public ICollection<ExcusedAbsence> ExcusedAbsences { get; } = [];
}
