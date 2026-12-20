using UA.Facade.DTO.Administration;

namespace UA.Facade.Interface.Administration;

/// <summary>Sign-in with user name and password, and the check of open sessions (FR-SEC-01).</summary>
public interface ISignInService
{
    /// <exception cref="Framework.Exceptions.BusinessRuleException">
    /// The user name or password is wrong, or the account is locked, not active or expired.
    /// </exception>
    Task<SignInResultDto> SignInAsync(SignInRequest request, CancellationToken cancellationToken = default);

    /// <summary>Returns the user of an open session with their current roles, or null when the session must end.</summary>
    Task<SignedInUserDto?> GetSessionAsync(int userId, Guid securityStamp, CancellationToken cancellationToken = default);

    /// <summary>The time without activity after which a session ends, as configured now.</summary>
    Task<TimeSpan> GetSessionTimeoutAsync(CancellationToken cancellationToken = default);
}
