using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using UA.Facade.Interface.Administration;
using UA.Framework.Time;

namespace UA.Web.UI.Infrastructure.Security;

/// <summary>
/// Checks the session on every request, so that a new password, a deactivated account or a role that started or ended
/// takes effect at once and not at the next sign-in (FR-SEC-01, FR-SEC-02, FR-SEC-04, SR-04).
/// </summary>
internal sealed class SessionEvents(ISignInService signInService, IClock clock) : CookieAuthenticationEvents
{
    /// <summary>
    /// Renews the cookie on every request: the timeout then counts from the last activity, not up to half of it earlier.
    /// The length is read again each time, so a changed timeout also holds for the sessions that are open (Q-06).
    /// </summary>
    public override async Task CheckSlidingExpiration(CookieSlidingExpirationContext context)
    {
        // The renewed cookie lives as long as the time between these two.
        context.Properties.ExpiresUtc = context.Properties.IssuedUtc
            + await signInService.GetSessionTimeoutAsync(context.HttpContext.RequestAborted);
        context.ShouldRenew = true;
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var user = context.Properties.ExpiresUtc > clock.Now
            && int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
                CultureInfo.InvariantCulture, out var userId)
            && Guid.TryParse(context.Principal.FindFirstValue(UasClaimTypes.SecurityStamp), out var securityStamp)
                ? await signInService.GetSessionAsync(userId, securityStamp,
                    context.Principal.HasClaim(claim => claim.Type == UasClaimTypes.CodeConfirmed), context.HttpContext.RequestAborted)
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
