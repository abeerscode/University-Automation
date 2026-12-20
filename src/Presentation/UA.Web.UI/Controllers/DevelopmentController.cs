using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace UA.Web.UI.Controllers;

/// <summary>UI-69: one page with every part, so the look can be checked in one place. Only in development.</summary>
[AllowAnonymous]
public class DevelopmentController(IWebHostEnvironment environment) : Controller
{
    public IActionResult Parts()
    {
        if (!environment.IsDevelopment())
            return NotFound();

        return View();
    }
}
