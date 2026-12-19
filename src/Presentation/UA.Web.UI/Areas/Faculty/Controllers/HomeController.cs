using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Faculty.Controllers;

[Area("Faculty")]
[Authorize(Policy = Policies.Faculty)]
public class HomeController : Controller
{
    public IActionResult Index() => View("AreaHome");
}
