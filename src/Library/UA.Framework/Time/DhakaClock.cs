namespace UA.Framework.Time;

/// <summary>The only code that reads the system clock (ADR-0008).</summary>
public sealed class DhakaClock(TimeProvider timeProvider) : IClock
{
    private static readonly TimeZoneInfo Dhaka = FindDhaka();

    public DhakaClock() : this(TimeProvider.System)
    {
    }

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Dhaka);

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);

    private static TimeZoneInfo FindDhaka() =>
        TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Dhaka", out var zone)
            ? zone
            : TimeZoneInfo.FindSystemTimeZoneById("Bangladesh Standard Time"); // Windows without ICU
}
