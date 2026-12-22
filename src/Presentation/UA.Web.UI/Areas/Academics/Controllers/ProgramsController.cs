using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The departments and their programs (FR-ACA-01).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.CurriculumView)]
public class ProgramsController(IProgramService programs) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await programs.ListAsync(cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.ProgramManage)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var department = await programs.GetAsync(id, cancellationToken);
        return View(new EditProgramViewModel
        {
            DepartmentId = id, ProgramId = department.Program?.Id, RowVersion = department.Program?.RowVersion,
            Code = department.Program?.Code ?? "", Name = department.Program?.Name ?? "", Department = department
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ProgramManage)]
    public async Task<IActionResult> Edit(EditProgramViewModel model, CancellationToken cancellationToken)
    {
        model.Department = await programs.GetAsync(model.DepartmentId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await programs.SaveAsync(new SaveProgramRequest(model.DepartmentId, model.ProgramId, model.RowVersion, model.Code, model.Name), cancellationToken);
        TempData.SetMessage(model.ProgramId is null
            ? $"The program of {model.Department.Name} is added."
            : $"The program of {model.Department.Name} is saved.");
        return RedirectToAction(nameof(Index));
    }
}
