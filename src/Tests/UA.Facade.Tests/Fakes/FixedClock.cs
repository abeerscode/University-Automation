using UA.Framework.Time;

namespace UA.Facade.Tests.Fakes;

public sealed class FixedClock : IClock
{
    public DateTimeOffset Now { get; set; } = new(2027, 1, 10, 9, 0, 0, TimeSpan.FromHours(6));

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);
}
