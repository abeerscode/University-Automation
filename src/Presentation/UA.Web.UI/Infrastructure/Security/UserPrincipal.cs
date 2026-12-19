using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using UA.Facade.DTO.Administration;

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
        claims.AddRange(user.Roles.Select(role => role.Role).Distinct().Select(role => new Claim(ClaimTypes.Role, role)));
        claims.AddRange(user.Roles.Where(role => role.DepartmentId is not null).Select(role =>
            new Claim(UasClaimTypes.RoleDepartment, string.Create(CultureInfo.InvariantCulture, $"{role.Role}:{role.DepartmentId}"))));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }
}
