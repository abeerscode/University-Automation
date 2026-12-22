namespace UA.Facade.Rules.Administration;

/// <summary>
/// The two ends of a session (FR-SEC-01, Q-25): after a time without activity, and after a time since the sign-in, also
/// for a user who stays active. Both lengths are configuration parameters.
/// </summary>
public static class SessionLimit
{
    /// <summary>The moment the session ends if nothing happens before it: the earlier of the two ends.</summary>
    public static DateTimeOffset EndsAt(
        DateTimeOffset signedInAt, DateTimeOffset lastActivity, TimeSpan idleTimeout, TimeSpan absoluteLimit)
    {
        var idleEnd = lastActivity + idleTimeout;
        var absoluteEnd = signedInAt + absoluteLimit;
        return idleEnd < absoluteEnd ? idleEnd : absoluteEnd;
    }

    /// <summary>True from the moment the time since the sign-in reaches the limit.</summary>
    public static bool IsPastAbsoluteLimit(DateTimeOffset signedInAt, DateTimeOffset now, TimeSpan absoluteLimit) =>
        now >= signedInAt + absoluteLimit;
}
