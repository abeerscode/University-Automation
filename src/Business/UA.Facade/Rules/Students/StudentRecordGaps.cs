using System.Linq.Expressions;
using UA.Entities.Students;
using UA.Entities.Students.Enums;

namespace UA.Facade.Rules.Students;

/// <summary>
/// Section 11.2: what a student record must hold and a migrated one may lack, until the Registrar's office fills it in (STU1,
/// open points 3 and 4).
/// </summary>
public static class StudentRecordGaps
{
    private static readonly (string Name, Expression<Func<Student, bool>> IsMissing)[] Gaps =
    [
        ("name in Bangla", s => s.NameBangla == null),
        ("NID or birth registration number", s => s.IdentityNumberType == null),
        ("email address", s => s.UserAccount.Email == null),
        ("mobile number", s => s.UserAccount.MobileNumber == null),
        ("present address", s => s.PresentAddress == null),
        ("permanent address", s => s.PermanentAddress == null),
        ("guardian", s => s.GuardianName == null || s.GuardianRelation == null || s.GuardianMobile == null),
        ("emergency contact", s => s.EmergencyContactName == null),
        ("photo", s => s.PhotoDocumentId == null),
        ("signature", s => s.SignatureDocumentId == null),
        ("SSC result", s => !s.PriorExams.Any(e => e.ExamLevel == ExamLevel.SSC)),
        ("HSC result", s => !s.PriorExams.Any(e => e.ExamLevel == ExamLevel.HSC))
    ];

    private static readonly (string Name, Func<Student, bool> IsMissing)[] Checks = [.. Gaps.Select(g => (g.Name, g.IsMissing.Compile()))];

    /// <summary>For the list: the students with at least one gap.</summary>
    public static Expression<Func<Student, bool>> Any { get; } = Combine();

    /// <summary>The gaps in words. The account and the examinations must be loaded.</summary>
    public static IReadOnlyList<string> Find(Student student) => [.. Checks.Where(c => c.IsMissing(student)).Select(c => c.Name)];

    private static Expression<Func<Student, bool>> Combine()
    {
        var student = Expression.Parameter(typeof(Student), "s");
        var parts = Gaps.Select(g => new Rename(g.IsMissing.Parameters[0], student).Visit(g.IsMissing.Body));
        return Expression.Lambda<Func<Student, bool>>(parts.Aggregate(Expression.OrElse), student);
    }

    private sealed class Rename(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
    }
}
