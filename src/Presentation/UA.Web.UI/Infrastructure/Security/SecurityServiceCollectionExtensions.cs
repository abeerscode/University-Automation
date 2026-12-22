using Microsoft.AspNetCore.Authentication.Cookies;
using UA.Framework.Security;

namespace UA.Web.UI.Infrastructure.Security;

internal static class SecurityServiceCollectionExtensions
{
    /// <summary>Cookie sign-in (ADR-0004, FR-SEC-01, FR-SEC-02) and the claims-based current user.</summary>
    public static IServiceCollection AddUasAuthentication(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "UAS.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                // The length of the session is the parameter SEC.SessionTimeoutMinutes, capped by SEC.SessionLimitHours after the
                // sign-in; set at sign-in and again by SessionEvents.
                options.SlidingExpiration = true;
                options.EventsType = typeof(SessionEvents);
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
            })
            .AddCookie(PendingSignIn.Scheme, options =>
            {
                options.Cookie.Name = PendingSignIn.Scheme;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = PendingSignIn.Lifetime;
                options.SlidingExpiration = false;
            });

        services.AddScoped<SessionEvents>();

        // With Always, forms fail on the plain-http development profile.
        services.AddAntiforgery(options => options.Cookie.SecurePolicy =
            environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        return services;
    }
}
