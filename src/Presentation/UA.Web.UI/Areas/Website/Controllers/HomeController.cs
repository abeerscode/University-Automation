using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Website.Controllers;

[Area("Website")]
[Authorize(Policy = Policies.Website)]
public class HomeController : Controller
{
    public IActionResult Index() => View("AreaHome");
}
