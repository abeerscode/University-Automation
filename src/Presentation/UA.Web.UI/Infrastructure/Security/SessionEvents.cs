using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using UA.Facade.Interface.Administration;
using UA.Framework.Time;

namespace UA.Web.UI.Infrastructure.Security;

/// <summary>
/// Checks the session on every request, so that a new password, a deactivated account or a role that started or ended
/// takes effect at once and not at the next sign-in (FR-SEC-01, FR-SEC-02, FR-SEC-04, SR-04). A session also ends at the
/// configured limit after the sign-in, even when the user stays active (Q-25).
/// </summary>
internal sealed class SessionEvents(ISignInService signInService, IClock clock) : CookieAuthenticationEvents
{
    /// <summary>
    /// Renews the cookie on every request: the timeout then counts from the last activity, not up to half of it earlier.
    /// The length is read again each time, so a changed timeout also holds for the sessions that are open (Q-06).
    /// </summary>
    public override async Task CheckSlidingExpiration(CookieSlidingExpirationContext context)
    {
        // Never later than the limit after the sign-in (Q-25). A session without its start is ended by ValidatePrincipal.
        // The renewed cookie lives from now as long as the time between IssuedUtc and ExpiresUtc.
        if (GetSignedInAt(context.Properties) is { } signedInAt)
            context.Properties.ExpiresUtc = context.Properties.IssuedUtc
                + (await signInService.GetSessionEndAsync(signedInAt, context.HttpContext.RequestAborted) - clock.Now);
        context.ShouldRenew = true;
    }

    /// <summary>Stores the moment of the sign-in in the cookie; it stays the same when the cookie is renewed.</summary>
    public static void SetSignedInAt(AuthenticationProperties properties, DateTimeOffset signedInAt) =>
        properties.Items[SignedInAtKey] = signedInAt.ToString("O", CultureInfo.InvariantCulture);

    private const string SignedInAtKey = "uas.signedInAt";

    private static DateTimeOffset? GetSignedInAt(AuthenticationProperties properties) =>
        properties.Items.TryGetValue(SignedInAtKey, out var text)
        && DateTimeOffset.TryParseExact(text, "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var signedInAt)
            ? signedInAt
            : null;

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        // IssuedUtc is the last activity. ExpiresUtc is no help here: CheckSlidingExpiration ran before and set it for the next cookie.
        var user = context.Properties.IssuedUtc + await signInService.GetSessionTimeoutAsync(context.HttpContext.RequestAborted) > clock.Now
            && GetSignedInAt(context.Properties) is { } signedInAt
            && int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
                CultureInfo.InvariantCulture, out var userId)
            && Guid.TryParse(context.Principal.FindFirstValue(UasClaimTypes.SecurityStamp), out var securityStamp)
                ? await signInService.GetSessionAsync(userId, securityStamp,
                    context.Principal.HasClaim(claim => claim.Type == UasClaimTypes.CodeConfirmed), signedInAt,
                    context.HttpContext.RequestAborted)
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
