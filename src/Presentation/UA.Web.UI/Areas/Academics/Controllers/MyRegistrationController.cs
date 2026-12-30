using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Academics;
using UA.Web.UI.Infrastructure.Authorization;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The own semester registration of a student (FR-ACA-08, UR-07, UR-08, UR-11).</summary>
[Area("Academics")]
[Authorize(Policy = Policies.OwnStudentPages)]
public class MyRegistrationController(IMyRegistrationService registrations) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await registrations.GetAsync(cancellationToken));

    /// <param name="lateFine">What the page said, so that nobody is charged a fine that was not shown.</param>
    /// <param name="cancellationToken">Ends the request.</param>
    [HttpPost]
    public async Task<IActionResult> Submit(decimal? lateFine, CancellationToken cancellationToken)
    {
        var state = await registrations.SubmitAsync(lateFine, cancellationToken);
        TempData.SetMessage(state == "Confirmed" ? "Your registration is confirmed." : "Your registration is submitted. It is confirmed as soon as its dues are paid.");
        return RedirectToAction(nameof(Index));
    }
}
