using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using UA.Facade.DTO.Administration;
using UA.Framework.Security;

namespace UA.Web.UI.Infrastructure.Security;

/// <summary>Turns the signed-in user into the claims that <see cref="CurrentUser"/> and the policies read.</summary>
internal static class UserPrincipal
{
    public static ClaimsPrincipal Create(SignedInUserDto user)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, user.DisplayName),
            new(UasClaimTypes.SecurityStamp, user.SecurityStamp.ToString())
        ];
        if (user.CodeConfirmed)
            claims.Add(new Claim(UasClaimTypes.CodeConfirmed, "true"));
        claims.AddRange(user.Roles.Select(held => held.Role).Distinct().Select(role => new Claim(ClaimTypes.Role, role)));
        claims.AddRange(user.Roles.Select(held => new Claim(UasClaimTypes.HeldRole,
            string.Create(CultureInfo.InvariantCulture, $"{held.Role}:{held.DepartmentId}:{held.ActingAppointmentId}"))));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static HeldRole ToHeldRole(string claimValue)
    {
        var parts = claimValue.Split(':');
        return new HeldRole(parts[0], ToId(parts[1]), ToId(parts[2]));

        static int? ToId(string text) => text.Length == 0 ? null : int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
