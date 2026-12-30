using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>Preparing, checking and publishing the class routine of a section (FR-ACA-11, UR-19).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.RoutineManage)]
public class RoutinesController(IRoutineService routines) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(RoutineListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await routines.ListAsync(model.TermId, model.DepartmentId, model.Page, cancellationToken);
        ModelState.Remove(nameof(model.TermId));
        model.TermId = model.Result.Term?.Id;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int termId, int sectionId, CancellationToken cancellationToken) => View(await routines.GetAsync(termId, sectionId, cancellationToken));

    /// <param name="offeringId">For a new class.</param>
    /// <param name="slotId">For the change of a class.</param>
    [HttpGet]
    public async Task<IActionResult> Slot(int termId, int sectionId, int? offeringId, int? slotId, CancellationToken cancellationToken)
    {
        var form = await routines.GetFormAsync(termId, sectionId, offeringId, slotId, cancellationToken);
        return View(new RoutineSlotViewModel
        {
            TermId = termId, SectionId = sectionId, OfferingId = form.Course.OfferingId, SlotId = slotId, RowVersion = form.Routine.RowVersion, Form = form,
            FacultyId = form.Present?.FacultyId ?? (form.Teachers.Count == 1 ? form.Teachers[0].Id : null), RoomId = form.Present?.RoomId, Day = form.Present?.Day,
            FirstPeriodId = form.Present?.FirstPeriodId, LastPeriodId = form.Present is { } p && p.LastPeriodId != p.FirstPeriodId ? p.LastPeriodId : null,
            From = form.IsPublished ? form.EarliestStart : null
        });
    }

    [HttpPost]
    public async Task<IActionResult> Slot(RoutineSlotViewModel model, CancellationToken cancellationToken)
    {
        model.Form = await routines.GetFormAsync(model.TermId, model.SectionId, model.OfferingId, model.SlotId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        model.Clashes = await routines.SaveSlotAsync(
            new SaveRoutineSlotRequest(model.TermId, model.SectionId, model.OfferingId, model.SlotId, model.RowVersion ?? "", model.ToValues(), model.AcceptsClashes ? model.Seen : []), cancellationToken);
        if (model.Clashes.Count > 0)
        {
            ModelState.Remove(nameof(model.AcceptsClashes));
            model.AcceptsClashes = false; // these clashes are new to the user
            return View(model);
        }

        TempData.SetMessage(model.Form.IsPublished ? "The routine is changed. The students and teachers are told." : "The class is in the routine.");
        return RedirectToAction(nameof(Details), new { model.TermId, model.SectionId });
    }

    [HttpGet]
    public async Task<IActionResult> End(int id, int termId, int sectionId, CancellationToken cancellationToken)
    {
        var model = await FillAsync(new EndRoutineSlotViewModel { Id = id, TermId = termId, SectionId = sectionId }, cancellationToken);
        (model.RowVersion, model.From) = (model.Form!.Routine.RowVersion, model.Form.IsPublished ? model.Form.EarliestStart : null);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> End(EndRoutineSlotViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await routines.EndSlotAsync(model.Id, model.RowVersion ?? "", model.Form!.IsPublished ? model.From : null, cancellationToken);
        TempData.SetMessage("The class is taken out of the routine.");
        return RedirectToAction(nameof(Details), new { model.TermId, model.SectionId });
    }

    [HttpGet]
    public async Task<IActionResult> Publish(int termId, int sectionId, CancellationToken cancellationToken)
    {
        var routine = await routines.GetAsync(termId, sectionId, cancellationToken);
        return View(new PublishRoutineViewModel { TermId = termId, SectionId = sectionId, RowVersion = routine.RowVersion, Routine = routine });
    }

    [HttpPost]
    public async Task<IActionResult> Publish(PublishRoutineViewModel model, CancellationToken cancellationToken)
    {
        model.Routine = await routines.GetAsync(model.TermId, model.SectionId, cancellationToken);
        if ((await routines.PublishAsync(model.TermId, model.SectionId, model.RowVersion ?? "", model.AcceptsClashes ? model.Seen : [], cancellationToken)).Count > 0)
        {
            ModelState.AddModelError(nameof(model.AcceptsClashes), "There are clashes. Confirm them, or go back and change the classes.");
            return View(model);
        }

        TempData.SetMessage("The routine is published. The students and teachers are told.");
        return RedirectToAction(nameof(Details), new { model.TermId, model.SectionId });
    }

    private async Task<EndRoutineSlotViewModel> FillAsync(EndRoutineSlotViewModel model, CancellationToken cancellationToken)
    {
        model.Form = await routines.GetFormAsync(model.TermId, model.SectionId, null, model.Id, cancellationToken);
        model.Slot = model.Form.Routine.Slots.Single(s => s.Id == model.Id);
        return model;
    }
}
