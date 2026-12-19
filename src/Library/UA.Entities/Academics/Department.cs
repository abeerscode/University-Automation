using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>
/// The departments that roles, parameters, approvals and notices refer to. (FR-SEC-03, FR-ACA-01, BR-01, BR-04,
/// SR-02)
/// </summary>
public class Department : AuditableEntity
{
    public string Code { get; set; } = "";

    public string IdCode { get; set; } = "";

    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;
}
