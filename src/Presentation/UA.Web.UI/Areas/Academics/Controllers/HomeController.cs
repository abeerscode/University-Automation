using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Academics.Controllers;

[Area("Academics")]
[Authorize(Policy = Policies.Academics)]
public class HomeController : Controller
{
    public IActionResult Index() => View("AreaHome");
}
