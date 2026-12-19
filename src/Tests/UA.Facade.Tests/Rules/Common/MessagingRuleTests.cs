using UA.Facade.Rules.Common;

namespace UA.Facade.Tests.Rules.Common;

public class MessagingRuleTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 9, 0, 0, TimeSpan.FromHours(6));

    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 15)]
    [InlineData(3, 60)]
    public void NFRINT07_Failed_message_is_tried_again(int attemptCount, int minutes) =>
        Assert.Equal(Now.AddMinutes(minutes), DeliveryRetrySchedule.NextAttempt(attemptCount, Now));

    [Fact]
    public void NFRINT07_Fourth_failure_is_final() => Assert.Null(DeliveryRetrySchedule.NextAttempt(4, Now));

    [Fact]
    public void SR16_Placeholders_are_filled_once_and_unknown_ones_stay() =>
        Assert.Equal("Dear {{Link}}, open {{Link}}", MessageTemplate.Render(
            "Dear {{RecipientName}}, open {{Link}}", new Dictionary<string, string> { ["RecipientName"] = "{{Link}}" }));
}
