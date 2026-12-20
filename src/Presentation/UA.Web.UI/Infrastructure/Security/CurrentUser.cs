using System.Globalization;
using System.Security.Claims;
using UA.Framework.Security;

namespace UA.Web.UI.Infrastructure.Security;

/// <summary>Reads the signed-in user from the claims that <see cref="UserPrincipal"/> wrote.</summary>
internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal =>
        httpContextAccessor.HttpContext?.User is { Identity.IsAuthenticated: true } user ? user : null;

    public int? UserId => int.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
        CultureInfo.InvariantCulture, out var id) ? id : null;

    public IReadOnlyCollection<HeldRole> HeldRoles =>
        [.. (Principal?.FindAll(UasClaimTypes.HeldRole) ?? []).Select(claim => UserPrincipal.ToHeldRole(claim.Value))];
}
