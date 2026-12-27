namespace UA.Web.UI.Tests.Common;

/// <summary>The time of the site under test. It stands still until a test moves it forward, and never goes back.</summary>
public sealed class TestTime : TimeProvider
{
    private DateTimeOffset _now = new(2027, 1, 10, 9, 0, 0, TimeSpan.FromHours(6));

    public override DateTimeOffset GetUtcNow() => _now.ToUniversalTime();

    public void Advance(TimeSpan time) => _now += time;
}
