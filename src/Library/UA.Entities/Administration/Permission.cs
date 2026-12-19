using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The actions the permission matrix controls. (FR-SEC-03, FR-SEC-12)</summary>
public class Permission : AuditableEntity
{
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public bool IsExport { get; set; }
}
