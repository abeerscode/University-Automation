using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Common;

namespace UA.Web.UI.Controllers;

/// <summary>
/// The first page after sign-in, the first item of the side menu (UI-18): one dashboard with the boxes of every role the user
/// holds (UI-23, UI-26). The System Administrator's boxes are UI-34; the other roles' come with their modules (UI-27 to UI-35).
/// </summary>
[Authorize]
public class DashboardController(IDashboardService dashboard) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await dashboard.GetAsync(cancellationToken));
}
