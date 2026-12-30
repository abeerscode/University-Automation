using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Infrastructure.Authorization;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The offerings of the signed-in teacher (FR-ACA-12, FR-FAC-07).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.AttendanceRecord)]
public class MyClassesController(IClassService classes) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? termId, CancellationToken cancellationToken) => View(await classes.GetMineAsync(termId, cancellationToken));
}

/// <summary>The classes of one offering with their attendance (FR-ACA-12, UR-16). The Facade checks who teaches it and who may correct it.</summary>
[Area("Academics")]
[Authorize(Policy = Policies.Classes)]
public class ClassesController(IClassService classes) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int offeringId, int page = 1, CancellationToken cancellationToken = default) => View(await classes.ListAsync(offeringId, page, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(ClassSheetViewModel model, CancellationToken cancellationToken)
    {
        ModelState.Clear();
        await FillAsync(model, cancellationToken);
        model.RowVersion = model.Sheet!.RowVersion;
        return View(model);
    }

    [HttpPost]
    [ActionName("Details")]
    public async Task<IActionResult> Save(ClassSheetViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(nameof(Details), model);
        await classes.SaveAsync(new SaveAttendanceRequest(model.Key, model.RowVersion ?? "", model.Statuses, model.Reason), cancellationToken);
        TempData.SetMessage("The attendance is saved.");
        return RedirectToAction(nameof(Index), new { model.OfferingId });
    }

    [HttpGet]
    [ActionName("Cancel")]
    public async Task<IActionResult> ShowCancel(CancelClassViewModel model, CancellationToken cancellationToken)
    {
        ModelState.Clear();
        await FillAsync(model, cancellationToken);
        model.RowVersion = model.Sheet!.RowVersion;
        return View(nameof(Cancel), model);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(CancelClassViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);
        await classes.CancelAsync(model.Key, model.RowVersion ?? "", model.Reason, cancellationToken);
        TempData.SetMessage("The class is cancelled. It is not counted as held.");
        return RedirectToAction(nameof(Index), new { model.OfferingId });
    }

    [HttpGet]
    public async Task<IActionResult> MakeUp(int offeringId, CancellationToken cancellationToken) =>
        View(new MakeUpViewModel { OfferingId = offeringId, Form = await classes.GetMakeUpFormAsync(offeringId, cancellationToken) });

    [HttpPost]
    public async Task<IActionResult> MakeUp(MakeUpViewModel model, CancellationToken cancellationToken)
    {
        model.Form = await classes.GetMakeUpFormAsync(model.OfferingId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);
        model.Clashes = await classes.PlanMakeUpAsync(new MakeUpRequest(model.OfferingId, model.Date!.Value, model.Start!.Value, model.End!.Value, model.RoomId!.Value, model.MakesUpForId,
            model.AcceptsClashes ? model.Seen : []), cancellationToken);
        if (model.Clashes.Count > 0)
        {
            ModelState.Remove(nameof(model.AcceptsClashes));
            model.AcceptsClashes = false; // these clashes are new to the user
            return View(model);
        }

        TempData.SetMessage("The make-up class is added. Record its attendance when it is held.");
        return RedirectToAction(nameof(Index), new { model.OfferingId });
    }

    private async Task FillAsync(ClassFormViewModel model, CancellationToken cancellationToken) => model.Sheet = await classes.GetAsync(model.Key, cancellationToken);
}
