using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>
/// The course equivalences between curriculum versions (FR-ACA-04, UR-23). The Coordinator writes, the Chairman approves.
/// Giving up a draft needs either right, so that action relies on the Facade's check behind the reading policy (SR-04).
/// </summary>
[Area("Academics")]
[Authorize(Policy = Permissions.CurriculumView)]
public class EquivalencesController(IEquivalenceService equivalences) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(EquivalenceListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await equivalences.SearchAsync(new EquivalenceSearchRequest(model.DepartmentId, model.Status, model.Page), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await equivalences.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.EquivalenceEdit)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        View(new CreateEquivalenceViewModel { Pairs = await equivalences.GetPairsAsync(cancellationToken) });

    [HttpPost]
    [Authorize(Policy = Permissions.EquivalenceEdit)]
    public async Task<IActionResult> Create(CreateEquivalenceViewModel model, CancellationToken cancellationToken)
    {
        model.Pairs = await equivalences.GetPairsAsync(cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var ids = model.Pair.Split('-').Select(part => int.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        var id = await equivalences.CreateAsync(new CreateEquivalenceRequest(ids[0], ids[1]), cancellationToken);
        TempData.SetMessage("The draft is made, with proposals. Check every course.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.EquivalenceEdit)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var table = await equivalences.GetAsync(id, cancellationToken);
        if (!table.CanEdit)
            return Forbid();
        return View(new EditEquivalenceViewModel
        {
            TableId = id, RowVersion = table.RowVersion, Table = table,
            Rows = [.. table.Lines.Select(l => new EquivalenceRow
            {
                OldLineId = l.OldLineId,
                Choice = !l.IsDecided ? null : l.NewLineId?.ToString(CultureInfo.InvariantCulture) ?? EditEquivalenceViewModel.None
            })]
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.EquivalenceEdit)]
    public async Task<IActionResult> Edit(EditEquivalenceViewModel model, CancellationToken cancellationToken)
    {
        model.Table = await equivalences.GetAsync(model.TableId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var choices = model.Rows.Where(r => !string.IsNullOrEmpty(r.Choice)).Select(r => new EquivalenceChoice(
            r.OldLineId, r.Choice == EditEquivalenceViewModel.None ? null : int.Parse(r.Choice!, CultureInfo.InvariantCulture)));
        await equivalences.SaveAsync(new SaveEquivalenceRequest(model.TableId, model.RowVersion, [.. choices]), cancellationToken);
        TempData.SetMessage("The table is saved.");
        return RedirectToAction(nameof(Details), new { id = model.TableId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.EquivalenceApprove)]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        var table = await equivalences.GetAsync(id, cancellationToken);
        if (!table.CanApprove)
            return Forbid();
        return View(new ApproveEquivalenceViewModel { TableId = id, RowVersion = table.RowVersion, Table = table });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.EquivalenceApprove)]
    public async Task<IActionResult> Approve(ApproveEquivalenceViewModel model, CancellationToken cancellationToken)
    {
        model.Table = await equivalences.GetAsync(model.TableId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await equivalences.ApproveAsync(new ApproveEquivalenceRequest(model.TableId, model.RowVersion, model.ReferenceNo), cancellationToken);
        TempData.SetMessage("The table is approved. It no longer changes; a correction is a new table.");
        return RedirectToAction(nameof(Details), new { id = model.TableId });
    }

    [HttpGet]
    public async Task<IActionResult> Withdraw(int id, CancellationToken cancellationToken)
    {
        var table = await equivalences.GetAsync(id, cancellationToken);
        if (!table.CanWithdraw)
            return Forbid();
        return View(new WithdrawEquivalenceViewModel { TableId = id, RowVersion = table.RowVersion, Table = table });
    }

    [HttpPost]
    public async Task<IActionResult> Withdraw(WithdrawEquivalenceViewModel model, CancellationToken cancellationToken)
    {
        model.Table = await equivalences.GetAsync(model.TableId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await equivalences.WithdrawAsync(new WithdrawEquivalenceRequest(model.TableId, model.RowVersion, model.Reason), cancellationToken);
        TempData.SetMessage("The draft is given up. It stays readable.");
        return RedirectToAction(nameof(Details), new { id = model.TableId });
    }
}
