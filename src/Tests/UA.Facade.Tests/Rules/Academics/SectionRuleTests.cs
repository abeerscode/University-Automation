using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class SectionRuleTests
{
    [Theory]
    [InlineData(40, 41, 80, null)]
    [InlineData(40, 1, 45, null)] // the tolerance of 5
    [InlineData(40, 1, 46, "at most 45")]
    [InlineData(40, 80, 41, "before the first roll")]
    [InlineData(1, 7, 7, null)]
    public void BR03_A_section_holds_its_capacity_and_the_tolerance(int capacity, int from, int to, string? expected)
    {
        var problem = SectionRule.FindProblem(capacity, new RollRange(from, to), tolerance: 5);

        if (expected is null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem);
    }

    [Theory]
    [InlineData(1, 40, 41, 80, false)]
    [InlineData(1, 41, 41, 80, true)]
    [InlineData(1, 120, 50, 60, true)]
    [InlineData(81, 120, 41, 80, false)]
    public void BR03_Two_sections_never_take_the_same_roll(int from, int to, int otherFrom, int otherTo, bool overlap) =>
        Assert.Equal(overlap, SectionRule.Overlap(new RollRange(from, to), new RollRange(otherFrom, otherTo)));

    [Fact]
    public void BR03_The_rolls_without_a_section_are_found()
    {
        Assert.Empty(SectionRule.FindGaps([new(41, 80), new(1, 40), new(81, 120)], 120));
        Assert.Equal([new RollRange(41, 80)], SectionRule.FindGaps([new(1, 40), new(81, 120)], 120));
        Assert.Equal([new RollRange(1, 40), new RollRange(81, 120)], SectionRule.FindGaps([new(41, 80)], 120));
        Assert.Equal([new RollRange(1, 30)], SectionRule.FindGaps([new(41, 80)], 30));
        Assert.Equal([new RollRange(1, 120)], SectionRule.FindGaps([], 120));
    }
}
