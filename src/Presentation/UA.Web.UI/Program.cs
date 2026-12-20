using System.Globalization;
using System.Security.Authentication;
using Microsoft.AspNetCore.Mvc;
using UA.Facade;
using UA.Framework.Options;
using UA.Integration;
using UA.Web.UI.Controllers;
using UA.Web.UI.Infrastructure.Authorization;
using UA.Web.UI.Infrastructure.Filters;
using UA.Web.UI.Infrastructure.Middleware;
using UA.Web.UI.Infrastructure.RateLimiting;
using UA.Web.UI.Infrastructure.Security;

// The interface is in English (A-02). Dates and numbers must not depend on the language of the server.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-GB");

var builder = WebApplication.CreateBuilder(args);

var connectionString = Environment.GetEnvironmentVariable("UNIVERSITYAUTOMATION_DB")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Database connection string is missing. Set UNIVERSITYAUTOMATION_DB or ConnectionStrings:DefaultConnection.");

// NFR-SEC-01. A host that ends TLS itself (IIS or a proxy) needs the same limit in its own settings.
builder.WebHost.ConfigureKestrel(kestrel =>
    kestrel.ConfigureHttpsDefaults(https => https.SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13));

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<ExpiredFormFilter>();
    options.Filters.Add<AutoValidateAntiforgeryTokenAttribute>();
    options.Filters.Add<DomainExceptionFilter>();
});
builder.Services.AddOptions<SiteOptions>().BindConfiguration(SiteOptions.SectionName)
    .Validate(site => Uri.TryCreate(site.BaseUrl, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps,
        "Set Site:BaseUrl to the https address of this site, for example https://uas.example.edu.bd.")
    .ValidateOnStart();
builder.Services.AddOptions<FirstAdministratorOptions>().BindConfiguration(FirstAdministratorOptions.SectionName);
builder.Services.AddUasRateLimiting();
builder.Services.AddUasAuthentication(builder.Environment);
builder.Services.AddUasAuthorization();
builder.Services.AddUniversityAutomationBusiness(connectionString);
builder.Services.AddUniversityAutomationIntegration(builder.Environment.IsDevelopment());

var app = builder.Build();

app.UseTrustedProxies();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// UI-62: "not found" and the other error statuses without a page of their own get a page of the normal layout.
app.UseStatusCodePagesWithReExecute("/Status/{0}");
app.UseHttpsRedirection();
app.UseRouting();
app.UseUasRateLimiting();
app.UseMiddleware<AuditContextMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute("areas", "{area:exists}/{controller=Home}/{action=Index}/{id?}")
   .WithStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}")
   .WithStaticAssets();

// UI-62: an address that matches no page shows "Page not found", also to a visitor.
app.MapFallbackToController(nameof(StatusController.Unknown), "Status");

await app.EnsureFirstAdministratorAsync();
app.Run();
