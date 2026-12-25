using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Framework.Security;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Infrastructure.Text;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>The configuration parameters of Section 13 (FR-SEC-08, SR-03).</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.ParameterView)]
public class ParametersController(IParameterAdministrationService parameters) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await parameters.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) =>
        View(await parameters.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.ParameterManage)]
    public async Task<IActionResult> Change(int id, int? departmentId, CancellationToken cancellationToken)
    {
        var parameter = await parameters.GetAsync(id, cancellationToken);
        var scope = parameter.Scopes.FirstOrDefault(s => s.DepartmentId == departmentId);
        if (scope is null)
            return NotFound();
        if (!scope.MayChange)
            return Forbid();

        return View(new ChangeParameterViewModel
        {
            Id = id,
            DepartmentId = departmentId,
            LastVersionNo = scope.LastVersionNo,
            Name = parameter.Name,
            ScopeName = scope.Name,
            PresentValue = scope.Value,
            Unit = parameter.Unit,
            AuthorityBody = parameter.AuthorityBody
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ParameterManage)]
    public async Task<IActionResult> Change(ChangeParameterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var change = new ParameterChange(
            model.Id, model.DepartmentId, model.LastVersionNo, model.Value, model.ReferenceNo, model.Reason, model.ConfirmedValue);
        if (await parameters.FindWarningAsync(change, cancellationToken) is { } warning)
        {
            model.Warning = warning;
            model.ConfirmedValue = model.Value; // sent back with the next click, and good for this value only
            ModelState.Remove(nameof(model.ConfirmedValue));
            return View(model);
        }

        var effectiveFrom = await parameters.ChangeAsync(change, cancellationToken);
        TempData.SetMessage($"The new value is saved. It applies from {DisplayText.Show(effectiveFrom)}.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }
}
