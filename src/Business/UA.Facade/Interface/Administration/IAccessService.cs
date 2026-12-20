using UA.Facade.DTO.Administration;
using UA.Framework.Exceptions;

namespace UA.Facade.Interface.Administration;

/// <summary>
/// Checks the signed-in user against the permission matrix (FR-SEC-03, SR-04). The policies of the web host use
/// <see cref="IsAllowedAsync"/>; every Facade service calls <see cref="RequireAsync"/> before it reads or changes anything.
/// </summary>
public interface IAccessService
{
    /// <summary>Whether any role of the user allows one of the actions.</summary>
    Task<bool> IsAllowedAsync(IReadOnlyCollection<string> permissions, CancellationToken cancellationToken = default);

    /// <summary>Returns how far the user's roles reach for this action.</summary>
    /// <param name="permission">A constant of <see cref="Framework.Security.Permissions"/>.</param>
    /// <param name="cancellationToken">Ends the query.</param>
    /// <exception cref="AccessDeniedException">No role of the user allows the action.</exception>
    Task<AccessScopeDto> RequireAsync(string permission, CancellationToken cancellationToken = default);

    /// <summary>Also requires that the role covers the department, or the whole university when it is null.</summary>
    /// <exception cref="AccessDeniedException">The action is not allowed, or not there.</exception>
    Task RequireForAsync(string permission, int? departmentId, CancellationToken cancellationToken = default);

    /// <summary>For something that belongs to one role: that role itself must allow the action and cover the department.</summary>
    /// <exception cref="AccessDeniedException">The user does not hold the role there, or it does not allow the action.</exception>
    Task RequireRoleForAsync(string permission, string role, int? departmentId, CancellationToken cancellationToken = default);

    /// <summary>How far one role of the user reaches for the action, to show only the buttons that work. Nothing is refused.</summary>
    Task<AccessScopeDto> FindScopeAsync(string permission, string role, CancellationToken cancellationToken = default);
}
