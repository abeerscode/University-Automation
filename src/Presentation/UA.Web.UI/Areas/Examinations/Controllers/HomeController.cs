using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Examinations.Controllers;

[Area("Examinations")]
[Authorize(Policy = Policies.Examinations)]
public class HomeController : Controller
{
    public IActionResult Index() => View("AreaHome");
}
