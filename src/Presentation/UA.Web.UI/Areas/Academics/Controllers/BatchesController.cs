using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The batches and their sections (FR-ACA-06). The Registrar makes those of the new year; a job does it in January otherwise.</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.BatchView)]
public class BatchesController(IBatchService batches, IAuthorizationService authorization, IClock clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(BatchListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await batches.SearchAsync(new BatchSearchRequest(model.DepartmentId, model.AdmissionYear, model.Page), cancellationToken);
        if ((await authorization.AuthorizeAsync(User, Permissions.BatchManage)).Succeeded)
            model.Missing = [.. (await batches.GetPlanAsync(clock.Today.Year, cancellationToken)).Where(p => !p.IsMade)];
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await batches.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.BatchManage)]
    public async Task<IActionResult> Create(int? admissionYear, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var year = admissionYear == today.Year || (admissionYear is null && today.Month < 7) ? today.Year : today.Year + 1;
        ModelState.Clear();
        return View(new CreateBatchesViewModel { AdmissionYear = year, Plan = await batches.GetPlanAsync(year, cancellationToken) });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.BatchManage)]
    public async Task<IActionResult> Create(CreateBatchesViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return RedirectToAction(nameof(Create));
        model.Plan = await batches.GetPlanAsync(model.AdmissionYear!.Value, cancellationToken);

        var made = await batches.CreateAsync(model.AdmissionYear.Value, model.Stamps, cancellationToken);
        TempData.SetMessage(made == 1 ? $"1 batch of {model.AdmissionYear} is made, with its sections." : $"{made} batches of {model.AdmissionYear} are made, with their sections.");
        return RedirectToAction(nameof(Index), new { model.AdmissionYear });
    }
}
