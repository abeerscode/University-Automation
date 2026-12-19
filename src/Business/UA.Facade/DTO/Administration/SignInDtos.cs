namespace UA.Facade.DTO.Administration;

public sealed record SignInRequest(string UserName, string Password);

/// <param name="SessionTimeout">The time without activity after which the session ends.</param>
public sealed record SignInResultDto(SignedInUserDto User, TimeSpan SessionTimeout);

/// <summary>A signed-in user with the roles in force today.</summary>
/// <param name="SecurityStamp">Changes with the password, roles or status; a session with an older stamp ends.</param>
public sealed record SignedInUserDto(
    int UserId, string UserName, string DisplayName, Guid SecurityStamp, IReadOnlyList<RoleInForceDto> Roles);

/// <param name="DepartmentId">Null when the role carries no department.</param>
public sealed record RoleInForceDto(string Role, int? DepartmentId);

/// <param name="Token">The secret from the link in the message.</param>
public sealed record ResetPasswordRequest(string Token, string NewPassword);
