using UA.Entities.Academics;
using UA.Entities.Common;
using UA.Entities.Faculty.Enums;

namespace UA.Entities.Faculty;

/// <summary>The academic side of a teacher's profile. (FR-FAC-01, FR-FAC-02, BR-30)</summary>
public class Faculty : AuditableEntity
{
    public int EmployeeId { get; set; }

    public Employee Employee { get; set; } = null!;

    /// <summary>Home department; teaching in another one is an assignment (FR-FAC-05).</summary>
    public int DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    public Designation Designation { get; set; }

    public FacultyType FacultyType { get; set; }

    public string? Specialisation { get; set; }

    /// <summary>0 when the person no longer teaches but keeps an office post.</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<FacultyQualification> Qualifications { get; } = [];
}
