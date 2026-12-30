using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Entities.Faculty;

/// <summary>
/// Who teaches an offering, from when to when. (FR-FAC-02, FR-FAC-05, FR-FAC-07, FR-FAC-08, FR-FAC-09, FR-FAC-11)
/// </summary>
public class OfferingTeacher : AuditableEntity
{
    public int OfferingId { get; set; }

    public Offering Offering { get; set; } = null!;

    /// <summary>A teacher of any department.</summary>
    public int FacultyId { get; set; }

    public FacultyMember Faculty { get; set; } = null!;

    /// <summary>Composite key with OfferingId: the assignment of the same offering that this one took over.</summary>
    public int? ReplacesId { get; set; }

    public OfferingTeacher? Replaces { get; set; }

    /// <summary>The recommendation of the Academic Committee, where the department records it (open point 4)</summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    public DateTimeOffset AssignedAt { get; set; }

    /// <summary>Null: current.</summary>
    public DateTimeOffset? EndedAt { get; set; }

    /// <summary>Required with EndedAt.</summary>
    public string? EndReason { get; set; }

    public ICollection<OfferingTeacherDuty> Duties { get; } = [];
}
