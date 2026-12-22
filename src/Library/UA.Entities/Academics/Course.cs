using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>
/// One course code of a department, the same in every curriculum version that uses it. (FR-ACA-02, BR-05, SR-02)
/// </summary>
public class Course : AuditableEntity
{
    public int DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    public string Code { get; set; } = "";
}
