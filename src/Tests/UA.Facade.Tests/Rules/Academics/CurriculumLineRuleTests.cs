using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class CurriculumLineRuleTests
{
    [Theory]
    [InlineData(0.5, true)]
    [InlineData(1.5, true)]
    [InlineData(3, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(1.25, false)]
    [InlineData(1000, false)]
    public void BR06_Credits_are_positive_with_at_most_one_decimal(double credits, bool isValid) => Assert.Equal(isValid, CurriculumLineRule.FindCreditsProblem((decimal)credits) is null);

    [Fact]
    public void FRACA02_A_course_has_a_code_and_a_title()
    {
        Assert.Equal("CSE 1101", CurriculumLineRule.NormalizeCode("  CSE \t 1101 "));
        Assert.Null(CurriculumLineRule.FindCodeProblem(new string('C', 20)));
        Assert.NotNull(CurriculumLineRule.FindCodeProblem(new string('C', 21)));
        Assert.NotNull(CurriculumLineRule.FindCodeProblem(""));
        Assert.Null(CurriculumLineRule.FindTitleProblem(new string('T', 200)));
        Assert.NotNull(CurriculumLineRule.FindTitleProblem(new string('T', 201)));
        Assert.NotNull(CurriculumLineRule.FindTitleProblem(""));
    }
}
