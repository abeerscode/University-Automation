using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using UA.Facade.Interface.Administration;

namespace UA.Web.UI.Infrastructure.Security;

/// <summary>
/// Checks the session on every request, so that a new password, a deactivated account or a role that started or ended
/// takes effect at once and not at the next sign-in (FR-SEC-01, FR-SEC-04, SR-04).
/// </summary>
internal sealed class SessionEvents(ISignInService signInService) : CookieAuthenticationEvents
{
    /// <summary>Renews the cookie on every request: the timeout then counts from the last activity, not up to half of it earlier.</summary>
    public override Task CheckSlidingExpiration(CookieSlidingExpirationContext context)
    {
        context.ShouldRenew = true;
        return Task.CompletedTask;
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var user = int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
                CultureInfo.InvariantCulture, out var userId)
            && Guid.TryParse(context.Principal.FindFirstValue(UasClaimTypes.SecurityStamp), out var securityStamp)
                ? await signInService.GetSessionAsync(userId, securityStamp, context.HttpContext.RequestAborted)
                : null;
        if (user is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(context.Scheme.Name);
            return;
        }

        context.ReplacePrincipal(UserPrincipal.Create(user));
    }
}
