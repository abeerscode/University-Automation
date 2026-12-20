using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using UA.Facade.DTO.Administration;

namespace UA.Web.UI.Infrastructure.Security;

/// <summary>
/// Remembers, between the password and the code, who gave the right password (FR-SEC-02). It is an encrypted cookie of its
/// own, so it opens no page: only the main cookie signs a person in.
/// </summary>
internal static class PendingSignIn
{
    public const string Scheme = "UAS.PendingSignIn";

    /// <summary>Longer than a code is valid, so that there is time to ask for a new one.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public static Task StartCodeStepAsync(this HttpContext context, PendingSignInDto pending) => context.SignInAsync(Scheme,
        new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, pending.UserId.ToString(CultureInfo.InvariantCulture)),
            new Claim(UasClaimTypes.SecurityStamp, pending.SecurityStamp.ToString())
        ], Scheme)));

    /// <summary>Returns null when no password was given in this browser, or too long ago.</summary>
    public static async Task<PendingSignInDto?> FindPendingSignInAsync(this HttpContext context)
    {
        var principal = (await context.AuthenticateAsync(Scheme)).Principal;
        return int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None, CultureInfo.InvariantCulture, out var userId)
            && Guid.TryParse(principal.FindFirstValue(UasClaimTypes.SecurityStamp), out var securityStamp)
                ? new PendingSignInDto(userId, securityStamp)
                : null;
    }

    public static Task EndCodeStepAsync(this HttpContext context) => context.SignOutAsync(Scheme);
}
