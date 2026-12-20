using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Models;

namespace UA.Web.UI.Controllers;

/// <summary>UI-62: an error status (page not found and others) as a page of the normal layout, with a way back.</summary>
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class StatusController : Controller
{
    /// <summary>Set for a page that a visitor sees in the public layout (Message.cshtml).</summary>
    public const string PublicPage = "PublicPage";

    /// <summary>An address that matches no page; without this, a visitor would be sent to sign in instead (SR-04).</summary>
    public IActionResult Unknown() => Index(StatusCodes.Status404NotFound);

    // Every method: a re-executed POST keeps its method.
    [Route("/Status/{code:int}")]
    public IActionResult Index(int code)
    {
        Response.StatusCode = code;
        ViewData[PublicPage] = true;
        var message = code switch
        {
            StatusCodes.Status404NotFound => new MessageViewModel("Page not found",
                "This page does not exist, or it was moved. Check the address, or choose the page in the menu."),
            StatusCodes.Status403Forbidden => new MessageViewModel("Access denied",
                "Your role does not allow this page. If you need it for your work, ask the System Administrator to check your roles."),
            StatusCodes.Status429TooManyRequests => new MessageViewModel("Too many requests",
                "Too many requests came from your connection in a short time. Wait a minute and try again."),
            _ => new MessageViewModel("Something went wrong",
                "The system could not complete your request. Go back and try again. If it fails again, contact the IT office.")
        };
        return View("Message", message);
    }
}
