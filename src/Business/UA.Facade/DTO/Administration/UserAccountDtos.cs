using UA.Framework.Common;

namespace UA.Facade.DTO.Administration;

/// <param name="Text">Part of the user name, name, email or mobile number.</param>
/// <param name="RoleCode">Only people who hold this role today.</param>
/// <param name="Status">A value of the account status; null for all.</param>
/// <param name="PageNumber">1 for the first page.</param>
public sealed record UserSearchRequest(string? Text, string? RoleCode, string? Status, int PageNumber, SortOrder? Sort = null);

/// <summary>The columns that sort the list of accounts (UI-40); by name when nothing is chosen.</summary>
public static class UserSort
{
    public const string Name = "name";
    public const string UserName = "user";
    public const string Status = "status";
}

public sealed record UserListItemDto(int Id, string UserName, string DisplayName, string Status, IReadOnlyList<string> RoleNames);

/// <param name="Version">Send it back with a change, so that an edit by someone else is noticed (SR-12).</param>
/// <param name="IsStudent">Another email address then needs a paper approval (FR-STU-16).</param>
public sealed record UserDetailsDto(
    int Id, string Version, string UserName, string DisplayName, string? Email, string? MobileNumber, string Status,
    DateOnly? ExpiresOn, bool HasPassword, DateTimeOffset? LastSignInAt, DateTimeOffset CreatedAt, IReadOnlyList<UserRoleDto> Roles, bool IsStudent);

/// <param name="State">In force, Upcoming, Ended or Revoked.</param>
public sealed record UserRoleDto(
    int Id, string RoleName, string? DepartmentName, DateOnly StartDate, DateOnly? EndDate, string State, string? RevocationReason)
{
    public bool CanBeRevoked => State is "In force" or "Upcoming";
}

/// <param name="Role">Null for an account that gets its roles from assignments, such as an external examiner.</param>
public sealed record CreateUserRequest(
    string UserName, string DisplayName, string? Email, string? MobileNumber, DateOnly? ExpiresOn, NewRole? Role);

/// <param name="OrderReferenceNo">For a role that needs an order (Q-10): the reference number of the order of the type ROLE.</param>
public sealed record NewRole(string RoleCode, int? DepartmentId, DateOnly StartDate, DateOnly? EndDate, string? OrderReferenceNo = null);

/// <param name="ApprovalReferenceNo">For the email address of a student: the approval of the type RECO (FR-STU-16).</param>
/// <param name="ApprovalReason">The reason of that change.</param>
public sealed record UpdateUserRequest(
    int Id, string Version, string DisplayName, string? Email, string? MobileNumber, DateOnly? ExpiresOn, string? ApprovalReferenceNo = null,
    string? ApprovalReason = null);
