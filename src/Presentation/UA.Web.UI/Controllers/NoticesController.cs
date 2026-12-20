using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Administration;

namespace UA.Web.UI.Controllers;

/// <summary>The published notices: all that concern a signed-in user, the public ones for a visitor (FR-SEC-10, FR-WEB-03).</summary>
[AllowAnonymous]
public class NoticesController(INoticeBoardService notices) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page, CancellationToken cancellationToken) => View(await notices.ListAsync(page, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await notices.GetAsync(id, cancellationToken));
}
