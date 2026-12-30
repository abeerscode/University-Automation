using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;
using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

/// <summary>BR-13, BR-14, BR-16, FR-EXM-12.</summary>
public class InCourseMarkRuleTests
{
    private static TestMark[] Out(decimal max, params int[] marks) => [.. marks.Select(m => new TestMark(m, max))];

    [Fact]
    public void BR13_The_best_3_of_4_tests_are_averaged_on_the_scale_of_30()
    {
        Assert.Equal(24m, InCourseMarkRule.BestOf(Out(20, 18, 14, 16, 5), 4, 3, 30)); // 48 of 60
        Assert.Equal(21.67m, InCourseMarkRule.BestOf(Out(30, 20, 20, 25, 0), 4, 3, 30)); // 65 of 90, half up
        Assert.Equal(30m, InCourseMarkRule.BestOf(Out(10, 10, 10, 10, 0), 4, 3, 30));
    }

    [Fact]
    public void BR13_The_best_2_of_3_count_in_a_smaller_course() => Assert.Equal(27m, InCourseMarkRule.BestOf(Out(20, 20, 16, 3), 3, 2, 30));

    [Fact]
    public void BR13_Tests_out_of_different_marks_are_compared_by_their_share()
    {
        // 9 of 10 is better than 15 of 20.
        TestMark[] tests = [new(9, 10), new(15, 20), new(10, 20)];
        Assert.Equal(24.75m, InCourseMarkRule.BestOf(tests, 3, 2, 30));
    }

    [Fact]
    public void FREXM12_A_missing_mark_leaves_the_part_open()
    {
        Assert.Null(InCourseMarkRule.BestOf(Out(20, 18, 14, 16), 4, 3, 30));
        Assert.Null(InCourseMarkRule.BestOf([], 4, 3, 30));
    }

    [Fact]
    public void BR14_A_part_marked_as_a_whole_is_scaled() => Assert.Equal(33.33m, InCourseMarkRule.Scale(new TestMark(50, 60), 40));

    [Theory]
    [InlineData("0", true)]
    [InlineData("20", true)]
    [InlineData("12.75", true)]
    [InlineData("-0.01", false)]
    [InlineData("20.01", false)]
    [InlineData("12.755", false)]
    public void FREXM12_A_mark_lies_in_the_range(string marks, bool isRight) =>
        Assert.Equal(isRight, InCourseMarkRule.FindMarkProblem(decimal.Parse(marks, System.Globalization.CultureInfo.InvariantCulture), 20) is null);

    [Theory]
    [InlineData(CourseType.Theory, MarkComponentType.ContinuousAssessment, true)]
    [InlineData(CourseType.Theory, MarkComponentType.Attendance, false)]
    [InlineData(CourseType.Theory, MarkComponentType.SemesterFinal, false)]
    [InlineData(CourseType.Sessional, MarkComponentType.LabPerformance, true)]
    [InlineData(CourseType.Sessional, MarkComponentType.FinalLabTest, true)]
    [InlineData(CourseType.Sessional, MarkComponentType.VivaVoce, true)]
    [InlineData(CourseType.Sessional, MarkComponentType.Attendance, false)]
    [InlineData(CourseType.ProjectThesis, MarkComponentType.Report, false)]
    [InlineData(CourseType.VivaVoce, MarkComponentType.VivaVoce, false)]
    public void FREXM12_The_course_teacher_marks_what_nobody_else_does(CourseType type, MarkComponentType part, bool isTheirs) =>
        Assert.Equal(isTheirs, InCourseMarkRule.IsInCourse(type, part));

    [Fact]
    public void BR13_One_test_may_be_a_mid_semester_test_or_an_assignment()
    {
        AssessmentKind[] others = [AssessmentKind.ClassTest, AssessmentKind.ClassTest];
        Assert.Null(InCourseMarkRule.FindTestProblem(AssessmentKind.Assignment, 20, others, 4));
        Assert.Null(InCourseMarkRule.FindTestProblem(AssessmentKind.ClassTest, 20, [.. others, AssessmentKind.Assignment], 4));
        Assert.NotNull(InCourseMarkRule.FindTestProblem(AssessmentKind.MidSemesterTest, 20, [.. others, AssessmentKind.Assignment], 4));
        Assert.NotNull(InCourseMarkRule.FindTestProblem(AssessmentKind.ClassTest, 20, [.. others, AssessmentKind.ClassTest, AssessmentKind.ClassTest], 4));
        Assert.NotNull(InCourseMarkRule.FindTestProblem(AssessmentKind.WholeComponent, 20, others, 4));
        Assert.NotNull(InCourseMarkRule.FindTestProblem(AssessmentKind.ClassTest, 0, others, 4));
        Assert.NotNull(InCourseMarkRule.FindTestProblem(AssessmentKind.ClassTest, 100.01m, others, 4));
    }

    [Fact]
    public void BR16_A_make_up_is_for_tests_and_comes_before_the_semester_final()
    {
        DateOnly finals = new(2027, 5, 20);
        Assert.Null(InCourseMarkRule.FindMakeUpProblem(AssessmentKind.ClassTest, finals.AddDays(-1), finals));
        Assert.Null(InCourseMarkRule.FindMakeUpProblem(AssessmentKind.MidSemesterTest, finals, null));
        Assert.NotNull(InCourseMarkRule.FindMakeUpProblem(AssessmentKind.ClassTest, finals, finals));
        Assert.NotNull(InCourseMarkRule.FindMakeUpProblem(AssessmentKind.Assignment, finals.AddDays(-1), finals));
        Assert.NotNull(InCourseMarkRule.FindMakeUpProblem(AssessmentKind.WholeComponent, finals.AddDays(-1), finals));
    }
}
