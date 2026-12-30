using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Faculty;
using UA.Framework.Security;
using UA.Web.UI.Areas.Faculty.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Faculty.Controllers;

/// <summary>The examiners and committee members of other universities (FR-FAC-06).</summary>
[Area("Faculty")]
[Authorize(Policy = Permissions.ExternalManage)]
public class ExternalExaminersController(IExternalExaminerService externals) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ExternalExaminerListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await externals.SearchAsync(model.Text, model.Page, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> FindAccount(string? text, CancellationToken cancellationToken) =>
        View(new ExternalAccountViewModel { Text = text, Accounts = await externals.FindAccountsAsync(text, cancellationToken) });

    [HttpGet]
    public async Task<IActionResult> Create(int accountId, CancellationToken cancellationToken)
    {
        var account = await externals.GetAccountAsync(accountId, cancellationToken);
        return View(new ExternalExaminerViewModel { AccountId = account.Id, UserName = account.UserName, Name = account.DisplayName });
    }

    [HttpPost]
    public async Task<IActionResult> Create(ExternalExaminerViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);
        await externals.AddAsync(model.AccountId!.Value, model.ToRequest(), cancellationToken);
        TempData.SetMessage($"{model.Name.Trim()} is added and can get a seat or a duty now.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var row = await externals.GetAsync(id, cancellationToken);
        return View(new ExternalExaminerViewModel
        {
            Id = id, RowVersion = row.RowVersion, UserName = row.UserName, Name = row.Name, Designation = row.Designation, University = row.University, DepartmentName = row.DepartmentName, IsActive = row.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ExternalExaminerViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);
        await externals.SaveAsync(model.Id!.Value, model.RowVersion ?? "", model.ToRequest(), cancellationToken);
        TempData.SetMessage("The external examiner is saved.");
        return RedirectToAction(nameof(Index));
    }
}
