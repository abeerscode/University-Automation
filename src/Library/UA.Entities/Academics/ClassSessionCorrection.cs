using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>The reason for a change after the 3 days. (FR-ACA-12, FR-SEC-07, BR-42)</summary>
public class ClassSessionCorrection : AuditableEntity
{
    public int ClassSessionId { get; set; }

    public ClassSession ClassSession { get; set; } = null!;

    public string Reason { get; set; } = "";
}
