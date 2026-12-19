using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Models;

namespace UA.Web.UI.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    /// <summary>Stub: the sign-in form comes with FR-SEC-01.</summary>
    [HttpGet]
    public IActionResult Login() => View("Message", new MessageViewModel(
        "Sign in",
        "Sign-in is not available yet because user accounts have not been set up. You can read the public pages meanwhile."));

    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("Message", new MessageViewModel(
            "Access denied",
            "Your role does not allow this page. If you need it for your work, ask the System Administrator to check your roles."));
    }
}
