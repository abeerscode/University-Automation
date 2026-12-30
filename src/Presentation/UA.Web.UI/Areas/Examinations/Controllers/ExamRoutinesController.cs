using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Examinations;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Examinations.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>The routine of an examination (FR-EXM-06): the examination office prepares it, the Controller publishes it, the departments read it.</summary>
[Area("Examinations")]
[Authorize(Policy = Permissions.ExamScheduleView)]
public class ExamRoutinesController(IExamRoutineService routines) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await routines.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.ExamScheduleManage)]
    public async Task<IActionResult> Plan(int id, CancellationToken cancellationToken)
    {
        var routine = await routines.GetAsync(id, cancellationToken);
        if (!routine.MayPrepare)
            return RedirectToAction(nameof(Details), new { id });
        return View(new PlanRoutineViewModel
        {
            Id = id, RowVersion = routine.RowVersion, Routine = routine, Starts = [.. routine.Times.Select(t => (TimeOnly?)t.Start)], Ends = [.. routine.Times.Select(t => (TimeOnly?)t.End)]
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ExamScheduleManage)]
    public async Task<IActionResult> Plan(PlanRoutineViewModel model, CancellationToken cancellationToken)
    {
        model.Routine = await routines.GetAsync(model.Id, cancellationToken);
        var times = model.FindTimes();
        if (times is null)
            ModelState.AddModelError("", "A sitting has only one of its two times. Enter when it starts and when it ends.");
        if (!ModelState.IsValid)
            return View(model);
        try
        {
            var result = await routines.PlanAsync(new PlanRoutineRequest(model.Id, model.RowVersion, times!, model.KeepsPlaced), cancellationToken);
            var placed = $"{result.Placed} {(result.Placed == 1 ? "paper has its" : "papers have their")} day now.";
            if (result.Unplaced.Count == 0)
                TempData.SetMessage(placed);
            else
                TempData.SetWarning($"{placed} No day has room for {string.Join(", ", result.Unplaced)}: add a sitting to the day, or rooms with seats.");
            return RedirectToAction(nameof(Details), new { model.Id });
        }
        catch (BusinessRuleException refused)
        {
            ModelState.AddModelError("", refused.Message);
            return View(model);
        }
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ExamScheduleManage)]
    public async Task<IActionResult> Move(int id, int courseId, CancellationToken cancellationToken)
    {
        var routine = await routines.GetAsync(id, cancellationToken);
        var model = new MovePaperViewModel { Id = id, CourseId = courseId, RowVersion = routine.RowVersion, Routine = routine };
        if (model.Paper is not { MayChange: true } paper)
            return RedirectToAction(nameof(Details), new { id });
        (model.Date, model.Start, model.End) = (paper.Date, paper.Time?.Start, paper.Time?.End);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ExamScheduleManage)]
    public Task<IActionResult> Move(MovePaperViewModel model, CancellationToken cancellationToken) => ChangeAsync(model,
        () => routines.MoveAsync(new MovePaperRequest(model.Id, model.CourseId, model.RowVersion, model.Date!.Value, new ExamTimeDto(model.Start!.Value, model.End!.Value)), cancellationToken),
        "The paper has its new time.", cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.ExamScheduleManage)]
    public Task<IActionResult> Swap(MovePaperViewModel model, CancellationToken cancellationToken)
    {
        foreach (var field in new[] { nameof(model.Date), nameof(model.Start), nameof(model.End) })
            ModelState.Remove(field); // they belong to the other form of the page
        if (model.OtherId is null)
            ModelState.AddModelError(nameof(model.OtherId), "Choose the other paper.");
        return ChangeAsync(model, () => routines.SwapAsync(model.Id, model.CourseId, model.OtherId!.Value, model.RowVersion, cancellationToken), "The two papers have changed places.", cancellationToken);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ExamSchedulePublish)]
    public async Task<IActionResult> Publish(int id, CancellationToken cancellationToken)
    {
        var routine = await routines.GetAsync(id, cancellationToken);
        return routine.MayPublish ? View(new PublishExamRoutineViewModel { Id = id, RowVersion = routine.RowVersion, Routine = routine }) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ExamSchedulePublish)]
    public async Task<IActionResult> Publish(PublishExamRoutineViewModel model, CancellationToken cancellationToken)
    {
        model.Routine = await routines.GetAsync(model.Id, cancellationToken); // the form shows it again when the publication is refused
        await routines.PublishAsync(model.Id, model.RowVersion, cancellationToken);
        TempData.SetMessage("The routine is published. The students and teachers get a message.");
        return RedirectToAction(nameof(Details), new { model.Id });
    }

    private async Task<IActionResult> ChangeAsync(MovePaperViewModel model, Func<Task> work, string message, CancellationToken cancellationToken)
    {
        model.Routine = await routines.GetAsync(model.Id, cancellationToken);
        if (model.Paper is null)
            return RedirectToAction(nameof(Details), new { model.Id });
        if (!ModelState.IsValid)
            return View(nameof(Move), model);
        try
        {
            await work();
        }
        catch (Exception refused) when (refused is BusinessRuleException or ConcurrencyException)
        {
            ModelState.AddModelError("", refused.Message);
            return View(nameof(Move), model);
        }

        TempData.SetMessage(message);
        return RedirectToAction(nameof(Details), new { model.Id });
    }
}
