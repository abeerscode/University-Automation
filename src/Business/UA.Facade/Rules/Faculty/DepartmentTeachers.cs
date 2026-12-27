using System.Linq.Expressions;
using UA.Entities.Faculty.Enums;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Rules.Faculty;

/// <summary>FR-SEC-10, FR-FAC-01: the teachers of a department are those with a post there who have not left, also while on leave.</summary>
public static class DepartmentTeachers
{
    public static Expression<Func<FacultyMember, bool>> Current { get; } =
        teacher => teacher.IsActive && teacher.Employee.Status != EmployeeStatus.Left;
}
