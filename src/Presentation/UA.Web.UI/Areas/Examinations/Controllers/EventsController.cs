using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Examinations;
using UA.Framework.Security;
using UA.Web.UI.Areas.Examinations.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>The semester-final and special examinations (FR-EXM-01). Only the Controller creates them; the others read.</summary>
[Area("Examinations")]
[Authorize(Policy = Permissions.ExamScheduleView)]
public class EventsController(IExamEventService events) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken, int page = 1) => View(await events.ListAsync(page, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await events.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.ExamEventManage)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) => View(new CreateExamViewModel { Terms = await events.GetChoicesAsync(cancellationToken) });

    [HttpPost]
    [Authorize(Policy = Permissions.ExamEventManage)]
    public async Task<IActionResult> Create(CreateExamViewModel model, CancellationToken cancellationToken)
    {
        model.Terms = await events.GetChoicesAsync(cancellationToken);
        var parts = model.Choice?.Split('-', 2);
        if (parts is not null && (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out _)))
            ModelState.AddModelError(nameof(model.Choice), "Choose the examination from the list.");
        if (!ModelState.IsValid)
            return View(model);
        var id = await events.CreateAsync(int.Parse(parts![0], CultureInfo.InvariantCulture), parts[1], cancellationToken);
        TempData.SetMessage("The examination is created. Its dates are those of the academic calendar.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ExamEventManage)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var exam = await events.GetAsync(id, cancellationToken);
        return exam.CanCancel ? View(new CancelExamViewModel { Id = id, RowVersion = exam.RowVersion, Exam = exam }) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ExamEventManage)]
    public async Task<IActionResult> Cancel(CancelExamViewModel model, CancellationToken cancellationToken)
    {
        model.Exam = await events.GetAsync(model.Id, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);
        await events.CancelAsync(model.Id, model.RowVersion, model.Reason, cancellationToken);
        TempData.SetMessage("The examination is cancelled.");
        return RedirectToAction(nameof(Index));
    }
}
