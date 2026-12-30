using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Academics;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The class periods of a department (FR-ACA-11, BR-06).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.ClassPeriodManage)]
public class ClassPeriodsController(IClassPeriodService periods) : Controller
{
    private const int FreeFields = 2;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await periods.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var model = await FillAsync(new ClassPeriodsViewModel { DepartmentId = id }, cancellationToken);
        var present = model.Department!.Versions[0];
        (model.VersionNo, model.Theory, model.Sessional) = (present.VersionNo, WithFree(present.Theory), WithFree(present.Sessional));
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ClassPeriodsViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var from = await periods.SaveAsync(model.DepartmentId, model.VersionNo, [.. model.Theory.OfType<TimeOnly>()], [.. model.Sessional.OfType<TimeOnly>()], model.Reason, cancellationToken);
        TempData.SetMessage($"The new class periods hold from {Infrastructure.Text.DisplayText.Show(from)}.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<ClassPeriodsViewModel> FillAsync(ClassPeriodsViewModel model, CancellationToken cancellationToken)
    {
        model.Department = (await periods.ListAsync(cancellationToken)).SingleOrDefault(d => d.DepartmentId == model.DepartmentId)
            ?? throw new NotFoundException("This department has no class periods. Choose one from the list.");
        return model;
    }

    /// <summary>Two empty fields to add periods; an emptied field takes a period out.</summary>
    private static List<TimeOnly?> WithFree(IEnumerable<TimeOnly> times) => [.. times.Cast<TimeOnly?>(), .. Enumerable.Repeat<TimeOnly?>(null, FreeFields)];
}
