using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The registrations of a semester, and who is not registered (FR-ACA-08, FR-ACA-09).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.RegistrationView)]
public class RegistrationsController(IRegistrationService registrations) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(RegistrationListViewModel model, CancellationToken cancellationToken) 
    {
        model.Result = await registrations.SearchAsync(model.ToRequest(), cancellationToken);
        ModelState.Remove(nameof(model.TermId));
        model.TermId = model.Result.Term?.Id;
        if (model.Result.Opening is { Status: "Queued" or "Running" })
            Response.Headers["Refresh"] = "5"; // SR-15: the progress is never older than 5 seconds
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await registrations.GetAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.RegistrationManage)]
    public async Task<IActionResult> Open(CancellationToken cancellationToken)
    {
        await registrations.RequestOpeningAsync(cancellationToken);
        TempData.SetMessage("The missing registrations are opened within half a minute.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.RegistrationExport)]
    public async Task<IActionResult> Export(RegistrationListViewModel model, ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await registrations.ExportAsync(model.ToRequest(), format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
