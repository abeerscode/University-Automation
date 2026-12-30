using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Finance;
using UA.Framework.Security;
using UA.Web.UI.Areas.Finance.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Finance.Controllers;

/// <summary>The fees of each department and their amounts (FR-FIN-01, FR-FIN-02).</summary>
[Area("Finance")]
[Authorize(Policy = Permissions.FeeRateView)]
public class FeesController(IFeeService fees, IReferenceDataService reference) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(FeeListViewModel model, CancellationToken cancellationToken)
    {
        model.DepartmentId ??= (await reference.GetDepartmentsAsync(cancellationToken)).Select(d => (int?)d.Id).FirstOrDefault();
        ModelState.Remove(nameof(model.DepartmentId));
        if (model.DepartmentId is { } departmentId)
            model.Fees = await fees.ListAsync(departmentId, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int? departmentId, CancellationToken cancellationToken) =>
        View(await fees.GetAsync(id, departmentId, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.FeeRateManage)]
    public async Task<IActionResult> SetRate(int id, int? departmentId, CancellationToken cancellationToken) =>
        View(new SetFeeRateViewModel { FeeTypeId = id, DepartmentId = departmentId, Fee = await fees.GetAsync(id, departmentId, cancellationToken) });

    [HttpPost]
    [Authorize(Policy = Permissions.FeeRateManage)]
    public async Task<IActionResult> SetRate(SetFeeRateViewModel model, CancellationToken cancellationToken)
    {
        model.Fee = await fees.GetAsync(model.FeeTypeId, model.DepartmentId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await fees.SetRateAsync(new SetFeeRateRequest(model.FeeTypeId, model.DepartmentId, model.CourseType, model.FromAdmissionYear!.Value, model.SemesterYear!.Value,
            model.SemesterNo!.Value, model.Amount!.Value, model.ApprovalReference), cancellationToken);
        TempData.SetMessage("The amount is set. Dues that exist keep their amount.");
        return RedirectToAction(nameof(Details), new { id = model.FeeTypeId, model.DepartmentId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.FeeRateManage)]
    public async Task<IActionResult> DueDays(int id, int? departmentId, CancellationToken cancellationToken)
    {
        var fee = await fees.GetAsync(id, departmentId, cancellationToken);
        return View(new DueDaysViewModel { FeeTypeId = id, DepartmentId = departmentId, RowVersion = fee.Fee.RowVersion, Days = fee.Fee.DueDays, Fee = fee });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.FeeRateManage)]
    public async Task<IActionResult> DueDays(DueDaysViewModel model, CancellationToken cancellationToken)
    {
        model.Fee = await fees.GetAsync(model.FeeTypeId, model.DepartmentId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await fees.SetDueDaysAsync(model.FeeTypeId, model.RowVersion, model.Days!.Value, cancellationToken);
        TempData.SetMessage("The days to pay are changed for new dues.");
        return RedirectToAction(nameof(Details), new { id = model.FeeTypeId, model.DepartmentId });
    }
}
