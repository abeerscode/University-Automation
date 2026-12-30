using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Faculty;

/// <summary>
/// Which teacher of a shared offering enters which component and is responsible for which part of the paper. (FR-FAC-05,
/// FR-FAC-08, BR-31, FR-EXM-03, FR-EXM-12)
/// </summary>
public class OfferingTeacherDuty : AuditableEntity
{
    /// <summary>Composite key with OfferingId.</summary>
    public int OfferingTeacherId { get; set; }

    public OfferingTeacher OfferingTeacher { get; set; } = null!;

    /// <summary>
    /// Denormalized: follows from the assignment; needed for the unique index "one teacher per duty". The composite key
    /// keeps the two equal.
    /// </summary>
    public int OfferingId { get; set; }

    /// <summary>
    /// ContinuousAssessment, SemesterFinal, LabPerformance, FinalLabTest, VivaVoce, Report, Presentation: every value of
    /// exm.MarkSchemeComponent except Attendance, because a department may put any of them in its scheme (BR-14)
    /// </summary>
    public MarkComponentType ComponentType { get; set; }

    /// <summary>A or B, only for SemesterFinal.</summary>
    public string? PaperPart { get; set; }

    public DateTimeOffset AssignedAt { get; set; }

    /// <summary>Null: current; set when the duty moves to somebody else or the assignment ends.</summary>
    public DateTimeOffset? EndedAt { get; set; }
}
