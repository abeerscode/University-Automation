using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>The class routine of a section for a semester, with its publication. (FR-ACA-11, UR-19)</summary>
public class ClassRoutine : AuditableEntity
{
    public int AcademicTermId { get; set; }

    public AcademicTerm AcademicTerm { get; set; } = null!;

    public int SectionId { get; set; }

    public Section Section { get; set; } = null!;

    /// <summary>Null while the department prepares it; students and teachers see only a published routine.</summary>
    public DateTimeOffset? PublishedAt { get; set; }

    public int? PublishedBy { get; set; }

    public UserAccount? PublishedByUser { get; set; }

    public ICollection<RoutineSlot> Slots { get; } = [];
}
