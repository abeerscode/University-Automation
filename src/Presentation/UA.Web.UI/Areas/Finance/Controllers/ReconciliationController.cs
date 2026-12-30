using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Finance;
using UA.Framework.Security;
using UA.Web.UI.Areas.Finance.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Finance.Controllers;

/// <summary>What the payment gateway paid out against what is recorded (FR-FIN-13, NFR-INT-05).</summary>
[Area("Finance")]
[Authorize(Policy = Permissions.GatewayReconcile)]
public class ReconciliationController(IReconciliationService reconciliation) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ReconciliationViewModel model, CancellationToken cancellationToken)
    {
        model.Report = await reconciliation.GetAsync(model is { From: { } from, To: { } to } ? new ReconciliationRequest(from, to) : null, cancellationToken);
        ModelState.Clear();
        (model.From, model.To) = (model.Report.From, model.Report.To);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.FinanceReportExport)]
    public async Task<IActionResult> Export(DateOnly from, DateOnly to, ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await reconciliation.ExportAsync(new ReconciliationRequest(from, to), format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    public async Task<IActionResult> Template(CancellationToken cancellationToken)
    {
        var file = await reconciliation.GetTemplateAsync(cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    public IActionResult Import() => View(new SettlementImportViewModel());

    [HttpPost]
    public async Task<IActionResult> Import(SettlementImportViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        using var content = new MemoryStream();
        await model.File!.CopyToAsync(content, cancellationToken);
        model.Result = await reconciliation.ImportAsync(new FileUpload(model.File.FileName, content.ToArray()), cancellationToken);
        if (model.Result.Problems.Count > 0)
            return View(model);

        TempData.SetMessage($"The settlement is imported: {model.Result.Added} new lines{(model.Result.KnownBefore > 0 ? $", and {model.Result.KnownBefore} that were known already" : "")}.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>For money that arrived although the payment failed, or was ended without money (FR-FIN-13).</summary>
    [HttpGet]
    public async Task<IActionResult> Find(FindAttemptViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await reconciliation.FindAttemptsAsync(model.TransactionId, model.Text, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Attempt(int id, string? transactionId, CancellationToken cancellationToken)
    {
        var details = await reconciliation.GetAttemptAsync(id, cancellationToken);
        return View(new AttemptViewModel { Id = id, RowVersion = details.RowVersion, TransactionId = transactionId, Details = details });
    }

    [HttpPost]
    public async Task<IActionResult> Attempt(AttemptViewModel model, CancellationToken cancellationToken)
    {
        model.Details = await reconciliation.GetAttemptAsync(model.Id, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await reconciliation.RecordAttemptAsync(new RecordAttemptRequest(model.Id, model.RowVersion, model.TransactionId, model.DueIds, model.Note), cancellationToken);
        TempData.SetMessage("The money is recorded in the ledger of the student.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public Task<IActionResult> End(int id, CancellationToken cancellationToken) => Attempt(id, null, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> End(AttemptViewModel model, CancellationToken cancellationToken)
    {
        model.Details = await reconciliation.GetAttemptAsync(model.Id, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await reconciliation.EndAttemptAsync(model.Id, model.RowVersion, model.Note, cancellationToken);
        TempData.SetMessage("The payment is ended without money. The dues stay open.");
        return RedirectToAction(nameof(Index));
    }
}
