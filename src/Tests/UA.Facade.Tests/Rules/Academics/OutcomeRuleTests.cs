using UA.Entities.Academics.Enums;
using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class OutcomeRuleTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void FRACA03_Strength_is_from_1_to_3(int strength, bool isAllowed) =>
        Assert.Equal(isAllowed, OutcomeRule.FindStrengthProblem(strength) is null);

    [Theory]
    [InlineData(CurriculumStatus.Draft, true)]
    [InlineData(CurriculumStatus.Approved, true)]
    [InlineData(CurriculumStatus.Withdrawn, false)]
    public void FRACA03_Outcomes_change_until_the_version_is_withdrawn(CurriculumStatus status, bool isAllowed) =>
        Assert.Equal(isAllowed, OutcomeRule.FindVersionProblem(status) is null);

    [Theory]
    [InlineData(CurriculumStatus.Draft, true)]
    [InlineData(CurriculumStatus.Approved, false)]
    [InlineData(CurriculumStatus.Withdrawn, false)]
    public void BR42_Only_the_lines_of_a_draft_are_removed_for_good(CurriculumStatus status, bool isRemoved) =>
        Assert.Equal(isRemoved, OutcomeRule.IsRemovedForGood(status));

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(255, true)]
    [InlineData(256, false)]
    public void FRACA03_A_number_is_positive_and_used_once(int number, bool isAllowed) =>
        Assert.Equal(isAllowed, OutcomeRule.FindNumberProblem("PO", number, [2, 3]) is null);

    [Fact]
    public void FRACA03_The_next_number_follows_the_highest_one()
    {
        Assert.Equal(1, OutcomeRule.NextNumber([]));
        Assert.Equal(5, OutcomeRule.NextNumber([4, 1]));
    }
}
