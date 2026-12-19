using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Administration.Controllers;

[Area("Administration")]
[Authorize(Policy = Policies.Administration)]
public class HomeController : Controller
{
    public IActionResult Index() => View("AreaHome");
}
