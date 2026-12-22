using UA.Facade.DTO.Administration;

namespace UA.Facade.Interface.Administration;

/// <summary>Sign-in with user name, password and, for some roles, a code; and the check of open sessions (FR-SEC-01, FR-SEC-02).</summary>
public interface ISignInService
{
    /// <summary>Checks the password. For a role that needs a second step, it sends a code instead of signing in.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">
    /// The user name or password is wrong, the account is locked, not active or expired, or a code cannot be sent to it.
    /// </exception>
    Task<PasswordStepDto> SignInAsync(SignInRequest request, CancellationToken cancellationToken = default);

    /// <summary>Checks the code and signs in.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">
    /// The code is wrong or too old, or the account is locked or has changed since the password was given.
    /// </exception>
    Task<SignInResultDto> ConfirmCodeAsync(PendingSignInDto pending, string code, CancellationToken cancellationToken = default);

    /// <summary>Sends another code. The earlier ones stop working.</summary>
    Task SendNewCodeAsync(PendingSignInDto pending, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the user of an open session with their current roles, or null when the session must end. It also ends when
    /// a role that needs a code has started since a sign-in without one.
    /// </summary>
    /// <param name="signedInAt">When the password (and code) were given; the session ends at the limit after it (Q-25).</param>
    Task<SignedInUserDto?> GetSessionAsync(
        int userId, Guid securityStamp, bool codeConfirmed, DateTimeOffset signedInAt, CancellationToken cancellationToken = default);

    /// <summary>The time without activity after which a session ends, as configured now.</summary>
    Task<TimeSpan> GetSessionTimeoutAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// When a session started at <paramref name="signedInAt"/> ends if nothing happens from now on: after the time without
    /// activity, but never later than the limit after the sign-in (FR-SEC-01, Q-25). Both lengths as configured now.
    /// </summary>
    Task<DateTimeOffset> GetSessionEndAsync(DateTimeOffset signedInAt, CancellationToken cancellationToken = default);
}
