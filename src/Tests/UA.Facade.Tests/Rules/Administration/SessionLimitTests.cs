using UA.Facade.Rules.Administration;
using UA.Facade.Tests.Fakes;

namespace UA.Facade.Tests.Rules.Administration;

public class SessionLimitTests
{
    private static readonly DateTimeOffset SignedInAt = new FixedClock().Now;
    private static readonly TimeSpan Idle = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan Limit = TimeSpan.FromHours(8);

    [Fact]
    public void FRSEC01_Early_in_the_session_the_time_without_activity_ends_it() =>
        Assert.Equal(SignedInAt.AddHours(2).AddMinutes(30),
            SessionLimit.EndsAt(SignedInAt, SignedInAt.AddHours(2), Idle, Limit));

    [Fact]
    public void FRSEC01_An_active_user_is_signed_out_at_the_limit_since_the_sign_in() =>
        Assert.Equal(SignedInAt.AddHours(8), SessionLimit.EndsAt(SignedInAt, SignedInAt.AddHours(7).AddMinutes(50), Idle, Limit));

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)] // the limit itself ends the session
    [InlineData(1, true)]
    public void FRSEC01_The_session_ends_when_the_limit_since_the_sign_in_is_reached(int secondsAfterLimit, bool expected) =>
        Assert.Equal(expected, SessionLimit.IsPastAbsoluteLimit(SignedInAt, SignedInAt + Limit + TimeSpan.FromSeconds(secondsAfterLimit), Limit));
}
