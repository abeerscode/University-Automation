using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Finance;
using UA.Web.UI.Areas.Finance.Models;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Finance.Controllers;

/// <summary>Stands for the page of the payment gateway. It exists only in development, where the payments are invented (Q-01).</summary>
[Area("Finance")]
[Authorize(Policy = Policies.OwnStudentPages)]
public class TestGatewayController(ITestGatewayService test) : Controller
{
    [HttpGet]
    public IActionResult Index(string id) => test.Find(id) is { } order ? View(new TestGatewayViewModel(id, order.Amount, order.ServiceCharge)) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Index(string id, string choice, CancellationToken cancellationToken)
    {
        if (test.Find(id) is null)
            return NotFound();
        await test.SettleAsync(id, choice, cancellationToken);
        return RedirectToAction("Payment", "MyFees", new { id });
    }
}
