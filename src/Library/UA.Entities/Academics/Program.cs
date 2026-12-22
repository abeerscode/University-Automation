using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>The degree program of a department. (FR-ACA-01, BR-01, BR-02)</summary>
public class Program : AuditableEntity
{
    public int DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;
}
