using UA.Entities.Common;

namespace UA.Entities.Faculty;

/// <summary>A degree of a teacher. (FR-FAC-01, FR-WEB-08)</summary>
public class FacultyQualification : AuditableEntity
{
    public int FacultyId { get; set; }

    public Faculty Faculty { get; set; } = null!;

    public string Degree { get; set; } = "";

    public string? Subject { get; set; }

    public string Institution { get; set; } = "";

    public short? AwardedYear { get; set; }

    /// <summary>Off for a line entered by mistake.</summary>
    public bool IsActive { get; set; } = true;
}
