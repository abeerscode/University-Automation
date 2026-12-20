using Microsoft.AspNetCore.Authorization;
using UA.Facade.Interface.Administration;

namespace UA.Web.UI.Infrastructure.Authorization;

/// <summary>Met when the permission matrix allows the user at least one of the actions (FR-SEC-03).</summary>
internal sealed class PermissionRequirement(params IReadOnlyCollection<string> permissions) : IAuthorizationRequirement
{
    public IReadOnlyCollection<string> Permissions { get; } = permissions;
}

internal sealed class PermissionHandler(IAccessService access) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true && await access.IsAllowedAsync(requirement.Permissions))
            context.Succeed(requirement);
    }
}
