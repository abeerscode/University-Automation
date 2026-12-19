namespace UA.Facade.Rules.Common;

/// <summary>NFR-INT-07: a failed message is tried again after 5, 15 and 60 minutes, then it is marked Failed.</summary>
public static class DeliveryRetrySchedule
{
    private static readonly int[] DelaysInMinutes = [5, 15, 60];

    /// <param name="attemptCount">The attempts made so far, the one that just failed included.</param>
    /// <returns>When to try again, or null when there are no tries left.</returns>
    public static DateTimeOffset? NextAttempt(int attemptCount, DateTimeOffset now) =>
        attemptCount <= DelaysInMinutes.Length ? now.AddMinutes(DelaysInMinutes[attemptCount - 1]) : null;
}
