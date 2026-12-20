using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Administration;

namespace UA.Web.UI.Controllers;

/// <summary>The signed-in person's own account, linked at the bottom of the side menu (UI-11).</summary>
[Authorize]
public class MyAccountController(IMyAccountService myAccountService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        await myAccountService.GetAsync(cancellationToken) is { } account ? View(account) : Challenge();

    /// <summary>"Stay signed in" (UI-64): a request of a signed-in person starts the session time again.</summary>
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult KeepAlive() => NoContent();
}
