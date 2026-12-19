using System.Globalization;
using System.Security.Claims;
using UA.Framework.Security;

namespace UA.Web.UI.Infrastructure.Security;

/// <summary>Reads the signed-in user from the authentication cookie's claims.</summary>
internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int? UserId =>
        IsAuthenticated && int.TryParse(Principal!.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
            CultureInfo.InvariantCulture, out var id)
            ? id
            : null;

    public IReadOnlyCollection<string> Roles => [.. Values(ClaimTypes.Role).Distinct()];

    public string? ActingRole => Values(UasClaimTypes.ActingRole).FirstOrDefault();

    public bool IsInRole(string role) => Values(ClaimTypes.Role).Contains(role);

    public IReadOnlyCollection<int> GetDepartmentIds(string role)
    {
        if (!IsInRole(role))
            return [];

        var prefix = role + ":";
        return [.. Values(UasClaimTypes.RoleDepartment)
            .Where(value => value.StartsWith(prefix, StringComparison.Ordinal))
            .Select(value => int.Parse(value.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture))
            .Distinct()];
    }

    private IEnumerable<string> Values(string claimType) =>
        IsAuthenticated ? Principal!.FindAll(claimType).Select(claim => claim.Value) : [];
}
