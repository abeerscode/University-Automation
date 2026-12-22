using UA.Entities.Academics;
using UA.Entities.Common;

namespace UA.Entities.Faculty;

/// <summary>The post of a non-faculty staff member, in a department or an office. (FR-FAC-04)</summary>
public class Staff : AuditableEntity
{
    public int EmployeeId { get; set; }

    public Employee Employee { get; set; } = null!;

    public string Designation { get; set; } = "";

    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public int? OfficeId { get; set; }

    public Office? Office { get; set; }

    /// <summary>0 when the person gave up this post but still teaches.</summary>
    public bool IsActive { get; set; } = true;
}
