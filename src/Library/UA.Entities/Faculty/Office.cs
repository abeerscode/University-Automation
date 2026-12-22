using UA.Entities.Common;

namespace UA.Entities.Faculty;

/// <summary>An office in which non-faculty staff work. (FR-FAC-04, Section 2.3)</summary>
public class Office : AuditableEntity
{
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;
}
