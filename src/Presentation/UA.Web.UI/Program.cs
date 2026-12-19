using Microsoft.AspNetCore.Mvc;
using UA.Facade;
using UA.Integration;
using UA.Web.UI.Infrastructure.Authorization;
using UA.Web.UI.Infrastructure.Filters;
using UA.Web.UI.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

var connectionString = Environment.GetEnvironmentVariable("UNIVERSITYAUTOMATION_DB")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Database connection string is missing. Set UNIVERSITYAUTOMATION_DB or ConnectionStrings:DefaultConnection.");

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<AutoValidateAntiforgeryTokenAttribute>();
    options.Filters.Add<DomainExceptionFilter>();
});
builder.Services.AddUasAuthentication(builder.Environment);
builder.Services.AddUasAuthorization();
builder.Services.AddUniversityAutomationBusiness(connectionString);
builder.Services.AddUniversityAutomationIntegration();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute("areas", "{area:exists}/{controller=Home}/{action=Index}/{id?}")
   .WithStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}")
   .WithStaticAssets();

app.Run();
