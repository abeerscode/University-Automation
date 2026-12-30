using UA.Entities.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Administration;
using UA.Framework.Constants;
using UA.Framework.Exceptions;

namespace UA.Facade.Implementation.Administration;

/// <summary>FR-SEC-01: a wrong password or code counts toward the lock of the account, wherever it is typed.</summary>
internal static class FailedSignIn
{
    /// <summary>Counts one more failure; the caller saves it.</summary>
    /// <returns>The refusal, or the news that the account is locked now.</returns>
    public static async Task<BusinessRuleException> RegisterAsync(
        UserAccount account, BusinessRuleException refusal, IConfigurationParameterService parameters, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var limit = await parameters.GetIntAsync(ParameterCodes.LockoutFailedAttempts, cancellationToken: cancellationToken);
        var lockMinutes = await parameters.GetIntAsync(ParameterCodes.LockoutMinutes, cancellationToken: cancellationToken);
        (account.FailedSignInCount, account.LockedUntil) = SignInLockout.RegisterFailure(account.FailedSignInCount, limit, lockMinutes, now);
        return account.LockedUntil is { } lockedUntil ? Locked(lockedUntil) : refusal;
    }

    public static BusinessRuleException Locked(DateTimeOffset until) => new("FR-SEC-01",
        $"This account is locked after too many failed sign-ins. Try again after {until:HH:mm}.");
}
