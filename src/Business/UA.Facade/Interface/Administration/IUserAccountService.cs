using UA.Facade.DTO.Administration;
using UA.Framework.Common;

namespace UA.Facade.Interface.Administration;

/// <summary>
/// The System Administrator's work on accounts and their roles (FR-SEC-04). Accounts are deactivated and roles revoked;
/// neither is ever deleted. A change of roles or status ends the open sessions of the person.
/// </summary>
public interface IUserAccountService
{
    Task<PagedResult<UserListItemDto>> SearchAsync(UserSearchRequest request, CancellationToken cancellationToken = default);

    Task<UserDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes the account and sends the user name and a link to set the password. Without an email address only the link
    /// goes out, because SMS is off for the other message until a provider is chosen (Q-02).
    /// </summary>
    /// <returns>The ID of the account.</returns>
    Task<int> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changing the email or mobile number stops the links sent before. Without a password yet, a new link goes out.</summary>
    Task UpdateAsync(UpdateUserRequest request, CancellationToken cancellationToken = default);

    Task AddRoleAsync(int userId, NewRole role, CancellationToken cancellationToken = default);

    /// <summary>Ends the role at once, or cancels one that has not started.</summary>
    Task RevokeRoleAsync(int userId, int userRoleId, string reason, CancellationToken cancellationToken = default);

    Task DeactivateAsync(int id, string reason, CancellationToken cancellationToken = default);

    Task ReactivateAsync(int id, string reason, CancellationToken cancellationToken = default);
}
