using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Examinations;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Examinations.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>Students with two papers at the same time, and the make-up days for the second one (FR-EXM-07).</summary>
[Area("Examinations")]
[Authorize(Policy = Permissions.ExamScheduleManage)]
public class ExamClashesController(IExamClashService clashes) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await clashes.GetAsync(id, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Place(int id, int courseId, int? sittingId, CancellationToken cancellationToken)
    {
        var list = await clashes.GetAsync(id, cancellationToken);
        var model = new MakeUpPaperViewModel { Id = id, CourseId = courseId, SittingId = sittingId, RowVersion = list.RowVersion, Clashes = list };
        if (!list.MayChange || model.Paper is null || model.MakeUp is { MayChange: false })
            return RedirectToAction(nameof(Details), new { id });
        var time = model.MakeUp?.Time ?? model.Open[0].Time;
        (model.Date, model.Start, model.End) = (model.MakeUp?.Date, time.Start, time.End);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Place(MakeUpPaperViewModel model, CancellationToken cancellationToken)
    {
        model.Clashes = await clashes.GetAsync(model.Id, cancellationToken);
        if (model.Paper is null)
            return RedirectToAction(nameof(Details), new { model.Id });
        if (!ModelState.IsValid)
            return View(model);
        try
        {
            await clashes.PlaceAsync(new MakeUpPaperRequest(model.Id, model.RowVersion, model.CourseId, model.SittingId, model.Date!.Value, new ExamTimeDto(model.Start!.Value, model.End!.Value)), cancellationToken);
        }
        catch (BusinessRuleException refused)
        {
            ModelState.AddModelError("", refused.Message);
            return View(model);
        }

        TempData.SetMessage(model.Clashes.IsPublished ? "The paper is on the make-up day. Its students get a message." : "The paper is on the make-up day.");
        return RedirectToAction(nameof(Details), new { model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Return(int id, int sittingId, CancellationToken cancellationToken)
    {
        var list = await clashes.GetAsync(id, cancellationToken);
        var model = new MakeUpPaperViewModel { Id = id, SittingId = sittingId, RowVersion = list.RowVersion, Clashes = list };
        return model.MakeUp is { MayChange: true, IsNeeded: false } ? View(model) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Return(int id, int sittingId, string rowVersion, CancellationToken cancellationToken)
    {
        await clashes.ReturnAsync(id, sittingId, rowVersion, cancellationToken);
        TempData.SetMessage("The students sit the paper at its ordinary time again.");
        return RedirectToAction(nameof(Details), new { id });
    }
}
