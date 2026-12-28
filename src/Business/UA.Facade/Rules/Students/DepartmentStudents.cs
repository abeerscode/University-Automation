using System.Linq.Expressions;
using UA.Entities.Students;
using UA.Entities.Students.Enums;

namespace UA.Facade.Rules.Students;

/// <summary>
/// FR-SEC-10, FR-STU-04: the students of a department are those who study there or come back: a student who awaits readmission or
/// is suspended stays in the lists of the department.
/// </summary>
public static class DepartmentStudents
{
    public static Expression<Func<Student, bool>> Current { get; } = student =>
        student.Status == StudentStatus.Active || student.Status == StudentStatus.AwaitingReadmission || student.Status == StudentStatus.Suspended;
}
