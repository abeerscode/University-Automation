using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The bodies and offices whose paper decisions are recorded. (BR-41, Section 2.3)</summary>
public class ApprovingBody : AuditableEntity
{
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public bool IsDepartmental { get; set; }
}
