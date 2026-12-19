namespace UA.DataAccess.Data.Seed;

internal static class SeedDefaults
{
    /// <summary>The creation time of every seed row. It is fixed, so that a new migration does not see a change.</summary>
    public static readonly DateTimeOffset CreatedAt = new(2026, 12, 19, 0, 0, 0, TimeSpan.FromHours(6));
}
