using UA.Entities.Examinations;
using UA.Framework.Security;

namespace UA.Facade.Rules.Examinations;

/// <summary>Q-05, Section 3: the System Administrator reads in the audit log that a mark or grade changed, but not its value. The Registrar and the Controller see it.</summary>
public static class MarkSecrecy
{
    private static readonly HashSet<string> ResultFields =
    [
        nameof(CourseResult.TotalMarks), nameof(CourseResult.LetterGrade), nameof(CourseResult.GradePoint), nameof(SemesterResult.Gpa), nameof(SemesterResult.Cgpa)
    ];

    /// <param name="table">As the audit log names it, for example exm.InCourseMark.</param>
    /// <param name="field">The column.</param>
    public static bool IsMark(string table, string field) => table switch
    {
        "exm.InCourseMark" or "exm.ExaminerMark" or "exm.StudentWorkMark" or "exm.CourseResultComponent" or "exm.OutcomeItemMark" => field == nameof(InCourseMark.Marks),
        "exm.CourseResult" or "exm.SemesterResult" or "exm.IssuedDocument" => ResultFields.Contains(field),
        "exm.CgpaDifference" => field is nameof(CgpaDifference.OfficialCgpa) or nameof(CgpaDifference.ComputedCgpa),
        _ => false
    };

    /// <param name="roles">The roles through which somebody reads the audit log.</param>
    public static bool MaySee(IReadOnlyCollection<string> roles) => roles.Contains(Roles.Registrar) || roles.Contains(Roles.ControllerOfExaminations);
}
