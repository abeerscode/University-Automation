using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Examinations;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Examinations.Models;
using UA.Web.UI.Infrastructure.Text;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>The grading scale of each department (FR-EXM-26, BR-18).</summary>
[Area("Examinations")]
[Authorize(Policy = Permissions.GradingScaleManage)]
public class GradingScalesController(IGradingScaleService scales) : Controller
{
    private static readonly string[] Letters = ["A+", "A", "A-", "B+", "B", "B-", "C+", "C", "D", "F"];

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await scales.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var model = await FillAsync(new GradingScaleViewModel { DepartmentId = id }, cancellationToken);
        var last = model.Department!.Versions[0];
        model.VersionNo = last.VersionNo;
        model.Grades = [.. Letters.Select(letter => last.Grades.SingleOrDefault(g => g.Letter == letter) is { } grade
            ? new GradeLineInput { Letter = letter, LowerBound = grade.LowerBound, Point = grade.Point } : new GradeLineInput { Letter = letter })];
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(GradingScaleViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        for (var i = 0; i < model.Grades.Count; i++)
            if (model.Grades[i].LowerBound is null != model.Grades[i].Point is null)
                ModelState.AddModelError($"Grades[{i}].{(model.Grades[i].Point is null ? "Point" : "LowerBound")}", $"Fill in both fields of {model.Grades[i].Letter}, or empty both.");
        if (!ModelState.IsValid)
            return View(model);
        var from = await scales.ChangeAsync(new ChangeGradingScaleRequest(model.DepartmentId, model.VersionNo,
            [.. model.Grades.Where(g => g is { LowerBound: not null, Point: not null }).Select(g => new GradeLineDto(g.Letter, g.Point!.Value, g.LowerBound!.Value))],
            model.Reason, model.ApprovalReference), cancellationToken);
        TempData.SetMessage($"The new scale holds from {DisplayText.Show(from)}.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<GradingScaleViewModel> FillAsync(GradingScaleViewModel model, CancellationToken cancellationToken)
    {
        model.Department = (await scales.ListAsync(cancellationToken)).SingleOrDefault(d => d.DepartmentId == model.DepartmentId)
            ?? throw new NotFoundException("This department has no grading scale. Choose one from the list.");
        return model;
    }
}
