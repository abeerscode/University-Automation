namespace UA.Facade.Rules.Administration;

/// <summary>The account lock of FR-SEC-01. The limit and the length are configuration parameters.</summary>
public static class SignInLockout
{
    public static bool IsLocked(DateTimeOffset? lockedUntil, DateTimeOffset now) => lockedUntil > now;

    /// <summary>Counts one more failure. The failure that reaches the limit locks the account and starts a new count.</summary>
    public static (int FailedCount, DateTimeOffset? LockedUntil) RegisterFailure(
        int failedCount, int limit, int lockMinutes, DateTimeOffset now) =>
        failedCount + 1 >= limit ? (0, now.AddMinutes(lockMinutes)) : (failedCount + 1, null);
}
