using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The kinds of decision. (BR-41, FR-SEC-09)</summary>
public class ApprovalType : AuditableEntity
{
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;
}
