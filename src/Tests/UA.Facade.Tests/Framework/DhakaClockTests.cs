using NSubstitute;
using UA.Framework.Time;

namespace UA.Facade.Tests.Framework;

public class DhakaClockTests
{
    [Theory]
    [InlineData("2026-12-31T17:59:59Z", "2026-12-31")]
    [InlineData("2026-12-31T18:00:00Z", "2027-01-01")]
    public void SR21_Day_changes_at_midnight_in_Dhaka(string utc, string expectedDate)
    {
        var timeProvider = Substitute.For<TimeProvider>();
        timeProvider.GetUtcNow().Returns(DateTimeOffset.Parse(utc, null));

        var clock = new DhakaClock(timeProvider);

        Assert.Equal(TimeSpan.FromHours(6), clock.Now.Offset);
        Assert.Equal(DateOnly.Parse(expectedDate, null), clock.Today);
    }
}
