using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Students.Controllers;

[Area("Students")]
[Authorize(Policy = Policies.Students)]
public class HomeController : Controller
{
    public IActionResult Index() => View("AreaHome");
}
