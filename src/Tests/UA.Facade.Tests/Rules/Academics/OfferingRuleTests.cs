using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class OfferingRuleTests
{
    [Theory]
    [InlineData(2, 1, 1, 2, 1, true)]
    [InlineData(2, 1, 1, 2, 2, false)]
    [InlineData(2, 1, 1, 1, 2, false)]
    [InlineData(4, 1, 2, 4, 1, true)] // a thesis over two semesters
    [InlineData(4, 1, 2, 4, 2, true)]
    [InlineData(3, 2, 2, 4, 1, true)] // over the end of a year
    [InlineData(3, 2, 2, 4, 2, false)]
    [InlineData(3, 2, 2, 3, 1, false)]
    public void FRACA07_A_course_is_offered_in_the_semesters_that_the_curriculum_gives(
        int year, int semester, int duration, int atYear, int atSemester, bool isTaught) =>
        Assert.Equal(isTaught, OfferingRule.IsTaught(year, semester, duration, new YearSemester(atYear, atSemester)));

    [Theory]
    [InlineData("2027-06-30", true)]
    [InlineData("2027-07-01", false)]
    [InlineData("2026-12-26", true)]
    public void BR42_The_offerings_of_a_semester_that_is_over_no_longer_change(string today, bool isAllowed) =>
        Assert.Equal(isAllowed, OfferingRule.FindEndedProblem(new DateOnly(2027, 6, 30), DateOnly.Parse(today, null)) is null);
}
