using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Web.UI.Models;

namespace UA.Web.UI.Controllers;

/// <summary>UI-69: one page with every part, so the look can be checked in one place. Only in development.</summary>
[AllowAnonymous]
public class DevelopmentController(IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public IActionResult Parts()
    {
        if (!environment.IsDevelopment())
            return NotFound();

        return View();
    }

    /// <summary>The example forms of the page send here; nothing is saved.</summary>
    [HttpPost]
    [ActionName(nameof(Parts))]
    public IActionResult PartsPosted()
    {
        if (!environment.IsDevelopment())
            return NotFound();

        TempData.SetMessage("Sent. Nothing is saved on this page.");
        return RedirectToAction(nameof(Parts));
    }
}
