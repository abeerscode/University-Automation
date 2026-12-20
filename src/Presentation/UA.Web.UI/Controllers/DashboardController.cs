using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace UA.Web.UI.Controllers;

/// <summary>The first page after sign-in, the first item of the side menu (UI-18). Its boxes come with UI-26 to UI-35.</summary>
[Authorize]
public class DashboardController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
