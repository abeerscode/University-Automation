using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Faculty;
using UA.Framework.Security;
using UA.Web.UI.Areas.Faculty.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Faculty.Controllers;

/// <summary>The offices in which staff members work (FR-FAC-04).</summary>
[Area("Faculty")]
[Authorize(Policy = Permissions.OfficeManage)]
public class OfficesController(IOfficeService offices) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await offices.GetAllAsync(cancellationToken));

    [HttpGet]
    public IActionResult Create() => View("Edit", new EditOfficeViewModel());

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var office = await offices.GetAsync(id, cancellationToken);
        return View(new EditOfficeViewModel
        {
            Id = office.Id, RowVersion = office.RowVersion, Code = office.Code, Name = office.Name, IsActive = office.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditOfficeViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await offices.SaveAsync(new SaveOfficeRequest(model.Id, model.RowVersion, model.Code, model.Name, model.IsActive), cancellationToken);
        TempData.SetMessage($"{model.Name.Trim()} is {(model.Id is null ? "added" : "saved")}.");
        return RedirectToAction(nameof(Index));
    }
}
