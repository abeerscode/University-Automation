using Microsoft.AspNetCore.Authentication.Cookies;
using UA.Framework.Security;

namespace UA.Web.UI.Infrastructure.Security;

internal static class SecurityServiceCollectionExtensions
{
    /// <summary>Cookie sign-in (ADR-0004, FR-SEC-01) and the claims-based current user.</summary>
    public static IServiceCollection AddUasAuthentication(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "UAS.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                // Default of "Session timeout" in Section 13; FR-SEC-08 makes it a configuration parameter.
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = true;
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
            });

        // With Always, forms fail on the plain-http development profile.
        services.AddAntiforgery(options => options.Cookie.SecurePolicy =
            environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        return services;
    }
}
