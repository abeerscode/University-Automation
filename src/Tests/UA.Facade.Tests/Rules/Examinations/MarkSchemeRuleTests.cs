using System.Globalization;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;
using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

public class MarkSchemeRuleTests
{
    /// <summary>"Attendance 10, SemesterFinal 90".</summary>
    private static SchemePart[] Parts(string text) => [.. text.Split(", ").Select(part => part.Split(' '))
        .Select(p => new SchemePart(Enum.Parse<MarkComponentType>(p[0]), decimal.Parse(p[1], CultureInfo.InvariantCulture)))];

    [Theory]
    [InlineData("Attendance 10, ContinuousAssessment 30, SemesterFinal 60")]
    [InlineData("Attendance 5, ContinuousAssessment 25, SemesterFinal 70")]
    [InlineData("SemesterFinal 100")]
    [InlineData("ContinuousAssessment 39.50, SemesterFinal 60.50")]
    public void BR13_A_theory_scheme_has_a_semester_final_and_adds_up_to_100(string parts) =>
        Assert.Null(MarkSchemeRule.FindProblem(CourseType.Theory, Parts(parts)));

    [Fact]
    public void BR13_A_theory_scheme_without_a_semester_final_is_refused() =>
        Assert.Contains("BR-13", MarkSchemeRule.FindProblem(CourseType.Theory, Parts("Attendance 10, ContinuousAssessment 90")), StringComparison.Ordinal);

    [Theory]
    [InlineData("Attendance 10, LabPerformance 40, FinalLabTest 30, VivaVoce 20")]
    [InlineData("LabPerformance 60, VivaVoce 40")]
    public void BR14_A_department_may_change_the_parts_of_a_sessional(string parts) =>
        Assert.Null(MarkSchemeRule.FindProblem(CourseType.Sessional, Parts(parts)));

    [Theory]
    [InlineData(CourseType.ProjectThesis, "Report 70, Presentation 30")]
    [InlineData(CourseType.Internship, "Report 60, Presentation 40")]
    [InlineData(CourseType.VivaVoce, "VivaVoce 100")]
    public void BR15_Projects_internships_and_vivas_have_their_own_parts(CourseType type, string parts) =>
        Assert.Null(MarkSchemeRule.FindProblem(type, Parts(parts)));

    [Theory]
    [InlineData(CourseType.Theory, "LabPerformance 40, SemesterFinal 60")]
    [InlineData(CourseType.Sessional, "LabPerformance 40, SemesterFinal 60")]
    [InlineData(CourseType.VivaVoce, "Report 100")]
    [InlineData(CourseType.Theory, "SemesterFinal 50, SemesterFinal 50")]
    public void FREXM11_A_part_of_another_course_type_or_twice_is_refused(CourseType type, string parts) =>
        Assert.Contains("belong", MarkSchemeRule.FindProblem(type, Parts(parts)), StringComparison.Ordinal);

    [Theory]
    [InlineData("Attendance 10, ContinuousAssessment 30, SemesterFinal 59.99", "99.99")]
    [InlineData("Attendance 10, ContinuousAssessment 30, SemesterFinal 60.01", "100.01")]
    public void FREXM11_The_components_must_add_up_to_100(string parts, string total) =>
        Assert.Contains(total, MarkSchemeRule.FindProblem(CourseType.Theory, Parts(parts)), StringComparison.Ordinal);

    [Theory]
    [InlineData("Attendance 0, SemesterFinal 100")]
    [InlineData("Attendance -10, ContinuousAssessment 50, SemesterFinal 60")]
    [InlineData("SemesterFinal 100.01")]
    [InlineData("Attendance 33.333, SemesterFinal 66.667")]
    public void FREXM11_The_marks_of_a_part_are_in_range_with_two_decimals(string parts) =>
        Assert.Contains("two decimals", MarkSchemeRule.FindProblem(CourseType.Theory, Parts(parts)), StringComparison.Ordinal);

    [Fact]
    public void FREXM11_The_order_of_the_parts_makes_no_difference() =>
        Assert.True(MarkSchemeRule.AreSame(Parts("Attendance 10, SemesterFinal 90"), Parts("SemesterFinal 90.00, Attendance 10.0")));
}
