using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The published class routine by section, teacher and room (Section 12.1, FR-ACA-11).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.RoutineView)]
public class WeekController(IRoutineService routines) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] WeekViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await routines.GetWeekAsync(new WeekRequest(model.TermId, model.By, model.Shown is null || model.Shown == model.By ? model.Id : null), cancellationToken);
        ModelState.Clear(); // the page shows what was found
        (model.TermId, model.By, model.Id) = (model.Result.Term?.Id, model.Result.By, model.Result.Chosen?.Id);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.RoutineExport)]
    public async Task<IActionResult> Export([FromForm] WeekViewModel model, [FromForm] ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await routines.ExportWeekAsync(new WeekRequest(model.TermId, model.By, model.Id), format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}

/// <summary>The own week of a student (FR-ACA-11).</summary>
[Area("Academics")]
[Authorize(Policy = Infrastructure.Authorization.Policies.OwnStudentPages)]
public class MyRoutineController(IMyRoutineService routine) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? termId, CancellationToken cancellationToken) => View(await routine.GetAsync(termId, cancellationToken));
}
