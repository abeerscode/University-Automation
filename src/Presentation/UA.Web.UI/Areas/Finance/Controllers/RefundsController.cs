using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Finance;
using UA.Framework.Security;
using UA.Web.UI.Areas.Finance.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Finance.Controllers;

/// <summary>The refunds until their transfer is made (FR-FIN-12).</summary>
[Area("Finance")]
[Authorize(Policy = Permissions.RefundManage)]
public class RefundsController(IRefundService refunds, IFinanceReportService reports) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(RefundListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await refunds.ListAsync(model.Status, model.Page, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.FinanceReportExport)]
    public async Task<IActionResult> Export(string? status, ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await reports.ExportRefundsAsync(status, format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken) =>
        View(new CompleteRefundViewModel { Id = id, Refund = await refunds.GetAsync(id, cancellationToken) });

    [HttpPost]
    public async Task<IActionResult> Complete(CompleteRefundViewModel model, CancellationToken cancellationToken)
    {
        model.Refund = await refunds.GetAsync(model.Id, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await refunds.CompleteAsync(model.Id, model.TransferReference, model.RefundedOn!.Value, cancellationToken);
        TempData.SetMessage("The refund is finished.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken) =>
        View(new CancelRefundViewModel { Id = id, Refund = await refunds.GetAsync(id, cancellationToken) });

    [HttpPost]
    public async Task<IActionResult> Cancel(CancelRefundViewModel model, CancellationToken cancellationToken)
    {
        model.Refund = await refunds.GetAsync(model.Id, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await refunds.CancelAsync(model.Id, model.Reason, cancellationToken);
        TempData.SetMessage("The refund is cancelled. The money is a credit of the student again.");
        return RedirectToAction(nameof(Index));
    }
}
