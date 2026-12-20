using UA.Entities.Administration;
using UA.Facade.Rules.Administration;
using UA.Facade.Tests.Fakes;

namespace UA.Facade.Tests.Rules.Administration;

public class SignInCodeTests
{
    private static readonly DateTimeOffset Now = new FixedClock().Now;

    [Theory]
    [InlineData(1, 0, true)]
    [InlineData(0, 0, false)] // the last moment has passed
    [InlineData(600, 4, true)]
    [InlineData(600, 5, false)]
    public void FRSEC02_A_code_works_until_it_expires_or_has_five_wrong_tries(int secondsLeft, int attempts, bool expected) =>
        Assert.Equal(expected, SignInCode.IsInForce(
            new VerificationToken { TokenHash = "hash", ExpiresAt = Now.AddSeconds(secondsLeft), AttemptCount = attempts }, Now));

    [Fact]
    public void FRSEC02_A_code_that_is_used_or_not_sent_yet_does_not_work()
    {
        Assert.False(SignInCode.IsInForce(new VerificationToken { TokenHash = "hash", ExpiresAt = Now.AddMinutes(5), UsedAt = Now }, Now));
        Assert.False(SignInCode.IsInForce(new VerificationToken(), Now));
    }
}
