using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class CurriculumPlacementTests
{
    [Theory]
    [InlineData(1, 1, 1, false, true)]
    [InlineData(4, 2, 1, false, true)]
    [InlineData(0, 1, 1, false, false)]
    [InlineData(5, 1, 1, false, false)]
    [InlineData(1, 3, 1, false, false)]
    public void BR02_Four_years_of_two_semesters(int year, int semester, int duration, bool project, bool fits) =>
        Assert.Equal(fits, CurriculumPlacement.FindProblem(year, semester, duration, project) is null);

    [Theory]
    [InlineData(4, 1, true, true)]
    [InlineData(3, 2, true, true)]
    [InlineData(4, 2, true, false)]
    [InlineData(4, 1, false, false)]
    public void BR07_Only_a_project_or_thesis_runs_over_two_semesters_and_ends_within_the_program(int year, int semester, bool project, bool fits) =>
        Assert.Equal(fits, CurriculumPlacement.FindProblem(year, semester, 2, project) is null);

    [Fact]
    public void BR07_Three_semesters_are_refused() => Assert.NotNull(CurriculumPlacement.FindProblem(1, 1, 3, true));

    [Theory]
    [InlineData(1, 1, 1, 1, 2, true)]
    [InlineData(1, 2, 1, 1, 2, false)]
    [InlineData(2, 1, 1, 1, 2, false)]
    [InlineData(3, 2, 1, 4, 1, true)]
    [InlineData(4, 1, 2, 4, 2, false)]
    [InlineData(3, 1, 2, 4, 1, true)]
    public void BR08_A_prerequisite_is_finished_before_the_course_starts(int reqYear, int reqSem, int reqDuration, int year, int semester, bool earlier) =>
        Assert.Equal(earlier, CurriculumPlacement.IsEarlier(reqYear, reqSem, reqDuration, year, semester));
}
