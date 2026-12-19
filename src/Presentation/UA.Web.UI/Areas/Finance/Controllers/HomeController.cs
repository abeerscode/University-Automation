using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Finance.Controllers;

[Area("Finance")]
[Authorize(Policy = Policies.Finance)]
public class HomeController : Controller
{
    public IActionResult Index() => View("AreaHome");
}
