using UA.Framework.Security;

namespace UA.Facade.DTO.Administration;

public sealed record SignInRequest(string UserName, string Password);

/// <summary>The outcome of a right password. Exactly one of the two is set.</summary>
/// <param name="SignedIn">The person is signed in.</param>
/// <param name="Pending">The person has a role that also needs a code, which is on its way (FR-SEC-02).</param>
public sealed record PasswordStepDto(SignInResultDto? SignedIn, PendingSignInDto? Pending);

/// <summary>Someone who gave the right password and still has to give the code. They are not signed in.</summary>
/// <param name="SecurityStamp">A new password, role or status in between makes the sign-in start again.</param>
public sealed record PendingSignInDto(int UserId, Guid SecurityStamp);

/// <param name="SessionTimeout">The time without activity after which the session ends.</param>
public sealed record SignInResultDto(SignedInUserDto User, TimeSpan SessionTimeout);

/// <summary>A signed-in user with the roles in force today.</summary>
/// <param name="SecurityStamp">Changes with the password, roles or status; a session with an older stamp ends.</param>
/// <param name="CodeConfirmed">Whether the person also gave a code at sign-in (FR-SEC-02).</param>
public sealed record SignedInUserDto(
    int UserId, string UserName, string DisplayName, Guid SecurityStamp, IReadOnlyList<HeldRole> Roles, bool CodeConfirmed);

/// <param name="Token">The secret from the link in the message.</param>
public sealed record ResetPasswordRequest(string Token, string NewPassword);
