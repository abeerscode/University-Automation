using UA.Entities.Faculty;
using UA.Entities.Academics.Enums;
using UA.Entities.Common;
using UA.Entities.Examinations;

namespace UA.Entities.Academics;

/// <summary>A course taught to one section in one semester. (FR-ACA-07, SR-02, FR-EXM-11)</summary>
public class Offering : AuditableEntity
{
    public int AcademicTermId { get; set; }

    public AcademicTerm AcademicTerm { get; set; } = null!;

    public int SectionId { get; set; }

    public Section Section { get; set; } = null!;

    public int CurriculumCourseId { get; set; }

    public CurriculumCourse CurriculumCourse { get; set; } = null!;

    /// <summary>The version in force on the first day of the semester, kept as it was (SR-03, NFR-DAT-02).</summary>
    public int MarkSchemeVersionId { get; set; }

    public MarkSchemeVersion MarkSchemeVersion { get; set; } = null!;

    public OfferingStatus Status { get; set; } = OfferingStatus.Active;

    public string? CancellationReason { get; set; }

    /// <summary>FAC2: everybody who teaches or taught it; the current ones have no EndedAt.</summary>
    public ICollection<OfferingTeacher> Teachers { get; } = [];
}
