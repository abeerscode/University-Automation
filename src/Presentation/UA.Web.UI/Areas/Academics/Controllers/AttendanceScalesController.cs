using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Infrastructure.Text;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The attendance marks scale of a department (FR-ACA-15, BR-12).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.AttendanceScaleManage)]
public class AttendanceScalesController(IAttendanceScaleService scales) : Controller
{
    private const int FreeBands = 2;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await scales.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var model = await FillAsync(new AttendanceScaleViewModel { DepartmentId = id }, cancellationToken);
        var present = model.Department!.Versions[0];
        (model.VersionNo, model.MaximumMarks) = (present.VersionNo, present.MaximumMarks);
        model.Bands = [.. present.Bands.Select(b => new ScaleBandViewModel { LowerBound = b.LowerBound, Marks = b.Marks }), .. Enumerable.Range(0, FreeBands).Select(_ => new ScaleBandViewModel())];
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(AttendanceScaleViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        for (var i = 0; i < model.Bands.Count; i++)
            if (model.Bands[i].LowerBound is null != model.Bands[i].Marks is null)
                ModelState.AddModelError($"Bands[{i}].{(model.Bands[i].Marks is null ? "Marks" : "LowerBound")}", "Fill in both fields of a band, or empty both.");
        if (!ModelState.IsValid)
            return View(model);
        var from = await scales.SaveAsync(model.DepartmentId, model.VersionNo, model.MaximumMarks!.Value,
            [.. model.Bands.Where(b => b is { LowerBound: not null, Marks: not null }).Select(b => new ScaleBandDto(b.LowerBound!.Value, b.Marks!.Value))], model.Reason, cancellationToken);
        TempData.SetMessage($"The new scale holds from {DisplayText.Show(from)}.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<AttendanceScaleViewModel> FillAsync(AttendanceScaleViewModel model, CancellationToken cancellationToken)
    {
        model.Department = (await scales.ListAsync(cancellationToken)).SingleOrDefault(d => d.DepartmentId == model.DepartmentId)
            ?? throw new NotFoundException("This department has no attendance scale. Choose one from the list.");
        return model;
    }
}
