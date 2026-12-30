using UA.Entities.Academics;
using UA.Entities.Common;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Entities.Faculty;

/// <summary>The mentor of a section, from when to when. (FR-FAC-10, UR-18, FR-ACA-14, UI-29)</summary>
public class MentorAssignment : AuditableEntity
{
    public int SectionId { get; set; }

    public Section Section { get; set; } = null!;

    public int FacultyId { get; set; }

    public FacultyMember Faculty { get; set; } = null!;

    public DateTimeOffset AssignedAt { get; set; }

    /// <summary>Null: current.</summary>
    public DateTimeOffset? EndedAt { get; set; }

    /// <summary>Required with EndedAt.</summary>
    public string? EndReason { get; set; }
}
