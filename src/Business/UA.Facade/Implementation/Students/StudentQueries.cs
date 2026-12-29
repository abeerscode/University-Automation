using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Students;
using UA.Framework.Exceptions;

namespace UA.Facade.Implementation.Students;

/// <summary>What every service that changes a student needs first.</summary>
internal static class StudentQueries
{
    /// <summary>The department of the present batch, which decides who may see and change the student (SR-04).</summary>
    public static async Task<int> DepartmentOfAsync(this IRepository<Student> students, string studentId, CancellationToken cancellationToken) =>
        await students.Query().Where(s => s.StudentId == studentId).Select(s => (int?)s.Section.Batch.Program.DepartmentId).SingleOrDefaultAsync(cancellationToken)
        ?? throw NotFound();

    /// <summary>
    /// The tracked row, marked as changed so that its RowVersion moves with every change of the record: two changes at the same
    /// moment conflict (SR-12). Check the access before.
    /// </summary>
    public static async Task<Student> LoadForChangeAsync(this IRepository<Student> students, string studentId, string rowVersion, CancellationToken cancellationToken)
    {
        var student = await students.Query().SingleAsync(s => s.StudentId == studentId, cancellationToken);
        if (Convert.ToBase64String(student.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        students.Update(student);
        return student;
    }

    public static NotFoundException NotFound() => new("There is no student with this ID. Search for the student in the list.");
}
