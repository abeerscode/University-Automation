using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Finance;
using UA.Framework.Security;
using UA.Web.UI.Areas.Finance.Models;
using UA.Web.UI.Infrastructure.Text;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Finance.Controllers;

/// <summary>The ledgers of the students, for the Accountant (FR-FIN-06 to FR-FIN-12, FR-FIN-15).</summary>
[Area("Finance")]
[Authorize(Policy = Permissions.LedgerView)]
public class LedgersController(ILedgerService ledgers, IRefundService refunds, IWaiverService waivers) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(LedgerListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await ledgers.SearchAsync(new LedgerSearchRequest(model.Text, model.DepartmentId, model.OnlyWithCredit, model.Page), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id, CancellationToken cancellationToken) => View(await ledgers.GetAsync(id, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Receipt(int id, CancellationToken cancellationToken)
    {
        var file = await ledgers.GetReceiptAsync(id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.BankDepositRecord)]
    public async Task<IActionResult> Deposit(string id, CancellationToken cancellationToken) => View(await FillAsync(new DepositViewModel(), id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.BankDepositRecord)]
    public async Task<IActionResult> Deposit(DepositViewModel model, CancellationToken cancellationToken)
    {
        await LoadAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var result = await ledgers.RecordDepositAsync(
            new BankDepositRequest(model.StudentId, model.RowVersion, model.BankSlipNumber, model.Amount!.Value, model.PaidOn!.Value, model.DueIds), cancellationToken);
        return Done(model, $"The deposit is recorded. The receipt is {result.ReceiptNo}."
            + (result.StillOpen > 0 ? $" Warning: the money does not cover {(result.StillOpen == 1 ? "1 of the dues" : $"{result.StillOpen} of the dues")} you chose; it stays open." : "")
            + (result.Credit > 0 ? $" {DisplayText.Money(result.Credit)} is a credit of the student now." : ""));
    }

    [HttpGet]
    [Authorize(Policy = Permissions.BankDepositRecord)]
    public async Task<IActionResult> UseCredit(string id, int paymentId, CancellationToken cancellationToken) =>
        View(await FillAsync(new UseCreditViewModel { PaymentId = paymentId }, id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.BankDepositRecord)]
    public async Task<IActionResult> UseCredit(UseCreditViewModel model, CancellationToken cancellationToken)
    {
        await LoadAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await ledgers.UseCreditAsync(model.StudentId, model.RowVersion, model.PaymentId, model.DueId!.Value, cancellationToken);
        return Done(model, "The due is paid out of the credit.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.PaymentReverse)]
    public async Task<IActionResult> Reverse(string id, int paymentId, CancellationToken cancellationToken) =>
        View(await FillAsync(new ReverseViewModel { PaymentId = paymentId }, id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.PaymentReverse)]
    public async Task<IActionResult> Reverse(ReverseViewModel model, CancellationToken cancellationToken)
    {
        await LoadAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await ledgers.ReverseAsync(new ReversePaymentRequest(model.StudentId, model.RowVersion, model.PaymentId, model.Reason, model.NewDueDate), cancellationToken);
        return Done(model, "The payment is reversed. Its receipt is void.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.RefundManage)]
    public async Task<IActionResult> Refund(string id, int paymentId, CancellationToken cancellationToken) =>
        View(await FillAsync(new RefundFormViewModel { PaymentId = paymentId }, id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.RefundManage)]
    public async Task<IActionResult> Refund(RefundFormViewModel model, CancellationToken cancellationToken)
    {
        await LoadAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await refunds.RecordAsync(new RefundRequest(model.StudentId, model.RowVersion, model.PaymentId, model.CancelDueId, model.Amount!.Value, model.Reason, model.Method,
            model.AccountReference, model.ApprovalReference), cancellationToken);
        return Done(model, "The refund is recorded. Complete it under Refunds when the transfer is made.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.WaiverManage)]
    public async Task<IActionResult> Waive(string id, CancellationToken cancellationToken) =>
        View(await FillAsync(new WaiverViewModel { Terms = await waivers.GetTermsAsync(cancellationToken) }, id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.WaiverManage)]
    public async Task<IActionResult> Waive(WaiverViewModel model, CancellationToken cancellationToken)
    {
        await LoadAsync(model, cancellationToken);
        model.Terms = await waivers.GetTermsAsync(cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await waivers.RecordAsync(new WaiverRequest(model.StudentId, model.RowVersion, model.TermId!.Value, model.Share, model.ApprovalReference), cancellationToken);
        return Done(model, "The free-studentship is recorded.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.WaiverManage)]
    public async Task<IActionResult> EndWaiver(string id, int waiverId, CancellationToken cancellationToken) =>
        View(await FillAsync(new RevokeWaiverViewModel { WaiverId = waiverId }, id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.WaiverManage)]
    public async Task<IActionResult> EndWaiver(RevokeWaiverViewModel model, CancellationToken cancellationToken)
    {
        await LoadAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await waivers.RevokeAsync(
            new RevokeWaiverRequest(model.StudentId, model.RowVersion, model.WaiverId, model.Reason, model.ApprovalReference, model.NewDueDate), cancellationToken);
        return Done(model, "The free-studentship has ended.");
    }

    private async Task<T> FillAsync<T>(T form, string studentId, CancellationToken cancellationToken) where T : LedgerForm
    {
        form.StudentId = studentId;
        await LoadAsync(form, cancellationToken);
        form.RowVersion = form.Ledger!.RowVersion;
        return form;
    }

    private async Task LoadAsync(LedgerForm form, CancellationToken cancellationToken) => form.Ledger = await ledgers.GetAsync(form.StudentId, cancellationToken);

    private RedirectToActionResult Done(LedgerForm form, string message)
    {
        TempData.SetMessage(message);
        return RedirectToAction(nameof(Details), new { id = form.StudentId });
    }
}
