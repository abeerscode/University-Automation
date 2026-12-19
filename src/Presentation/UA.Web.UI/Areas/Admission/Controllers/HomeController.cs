using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Admission.Controllers;

[Area("Admission")]
[Authorize(Policy = Policies.Admission)]
public class HomeController : Controller
{
    public IActionResult Index() => View("AreaHome");
}
