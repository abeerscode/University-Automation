using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Examinations;
using UA.Framework.Security;
using UA.Web.UI.Areas.Examinations.Models;
using UA.Web.UI.Infrastructure.Text;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>The mark schemes of the department (FR-EXM-11).</summary>
[Area("Examinations")]
[Authorize(Policy = Permissions.MarkSchemeManage)]
public class MarkSchemesController(IMarkSchemeService schemes) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await schemes.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await schemes.GetAsync(id, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Add(string? courseType, CancellationToken cancellationToken)
    {
        var model = new AddMarkSchemeViewModel { CourseType = courseType ?? "" };
        await FillAsync(model, cancellationToken);
        if (model.Departments.Count == 1)
            model.DepartmentId = int.Parse(model.Departments[0].Value, CultureInfo.InvariantCulture);
        if (schemes.GetCourseTypes().TryGetValue(model.CourseType, out var parts))
            model.Parts = [.. parts.Select(p => new MarkSchemePartInput { Type = p, MaxMarks = parts.Count == 1 ? 100 : null })];
        ModelState.Clear(); // nothing is filled in yet, so nothing is wrong yet
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Add(AddMarkSchemeViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var id = await schemes.AddAsync(new AddMarkSchemeRequest(
            model.DepartmentId!.Value, model.CourseType, model.Name, model.FilledIn(), model.ReferenceNo, model.Reason), cancellationToken);
        TempData.SetMessage($"The mark scheme {model.Name.Trim()} is added. New curricula can use it.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Change(int id, CancellationToken cancellationToken)
    {
        var scheme = await schemes.GetAsync(id, cancellationToken);
        if (!scheme.CanChangeParts)
            return NotFound();
        var last = scheme.Versions[0];
        return View(new ChangeMarkSchemeViewModel
        {
            Id = id, LastVersionNo = last.VersionNo, Scheme = scheme, CourseTypeText = MarkSchemeText.CourseType(scheme.CourseType),
            Parts = [.. scheme.AllowedParts.Select(type => new MarkSchemePartInput
            {
                Type = type, MaxMarks = last.Parts.SingleOrDefault(p => p.Type == type)?.MaxMarks
            })]
        });
    }

    [HttpPost]
    public async Task<IActionResult> Change(ChangeMarkSchemeViewModel model, CancellationToken cancellationToken)
    {
        model.Scheme = await schemes.GetAsync(model.Id, cancellationToken);
        model.CourseTypeText = MarkSchemeText.CourseType(model.Scheme.CourseType);
        if (!ModelState.IsValid)
            return View(model);

        var start = await schemes.ChangeAsync(new ChangeMarkSchemeRequest(
            model.Id, model.LastVersionNo, model.FilledIn(), model.ReferenceNo, model.Reason), cancellationToken);
        TempData.SetMessage($"The new marks are saved. They apply from {DisplayText.Show(start)}.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var scheme = await schemes.GetAsync(id, cancellationToken);
        return View(new EditMarkSchemeViewModel { Id = id, RowVersion = scheme.RowVersion, Name = scheme.Name, IsActive = scheme.IsActive });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditMarkSchemeViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await schemes.SaveAsync(new SaveMarkSchemeRequest(model.Id, model.RowVersion, model.Name, model.IsActive), cancellationToken);
        TempData.SetMessage($"The mark scheme {model.Name.Trim()} is saved.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    private async Task FillAsync(AddMarkSchemeViewModel model, CancellationToken cancellationToken)
    {
        model.CourseTypeText = MarkSchemeText.CourseType(model.CourseType);
        model.Departments = [.. (await schemes.GetDepartmentsAsync(cancellationToken))
            .Select(d => new SelectListItem(d.Name, d.Id.ToString(CultureInfo.InvariantCulture)))];
    }
}
