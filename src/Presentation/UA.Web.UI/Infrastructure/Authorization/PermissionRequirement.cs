using Microsoft.AspNetCore.Authorization;
using UA.Facade.Interface.Administration;

namespace UA.Web.UI.Infrastructure.Authorization;

/// <summary>Met when the permission matrix allows the user at least one of the actions (FR-SEC-03), or when the user holds one of the roles.</summary>
internal sealed class PermissionRequirement(params IReadOnlyCollection<string> permissions) : IAuthorizationRequirement
{
    /// <summary>The roles whose own pages, about the person alone, need no permission.</summary>
    public IReadOnlyCollection<string> OwnerRoles { get; init; } = [];

    public IReadOnlyCollection<string> Permissions { get; } = permissions;
}

internal sealed class PermissionHandler(IAccessService access) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return;
        if (requirement.OwnerRoles.Any(context.User.IsInRole) || (requirement.Permissions.Count > 0 && await access.IsAllowedAsync(requirement.Permissions)))
            context.Succeed(requirement);
    }
}
