using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Finance;
using UA.Web.UI.Areas.Finance.Models;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Finance.Controllers;

/// <summary>The own dues, payments and receipts of a student, and paying online (UR-12, FR-FIN-05, FR-FIN-07, FR-FIN-08, FR-FIN-17).</summary>
[Area("Finance")]
[Authorize(Policy = Policies.OwnStudentPages)]
public class MyFeesController(IMyFeesService fees, IOnlinePaymentService online) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await fees.GetAsync(cancellationToken) is { } ledger ? new MyFeesViewModel(ledger, online.IsAvailable && ledger.OpenDues.Count > 0) : null);

    [HttpGet]
    public async Task<IActionResult> Receipt(int id, CancellationToken cancellationToken)
    {
        var file = await fees.GetReceiptAsync(id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>Shows the amount and the charge of the gateway before anything is paid (FR-FIN-17).</summary>
    [HttpGet]
    public async Task<IActionResult> Pay(List<int> dueIds, CancellationToken cancellationToken)
    {
        var plan = await online.PlanAsync(dueIds, cancellationToken);
        return View(new PayOnlineViewModel { DueIds = dueIds, Total = plan.Total, Plan = plan });
    }

    [HttpPost]
    public async Task<IActionResult> Pay(PayOnlineViewModel model, CancellationToken cancellationToken)
    {
        model.Plan = await online.PlanAsync(model.DueIds, cancellationToken);
        return Redirect(await online.StartAsync(model.DueIds, model.Total, cancellationToken));
    }

    /// <summary>Where the gateway sends the payer back to. The message of the gateway decides, not this visit.</summary>
    [HttpGet]
    public async Task<IActionResult> Payment(string id, CancellationToken cancellationToken) => View(await online.GetAsync(id, cancellationToken));
}
