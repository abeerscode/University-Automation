using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Finance;
using UA.Framework.Security;
using UA.Web.UI.Areas.Finance.Models;

namespace UA.Web.UI.Areas.Finance.Controllers;

/// <summary>The free-studentships of a semester (FR-FIN-16). They are granted in the ledger of the student.</summary>
[Area("Finance")]
[Authorize(Policy = Permissions.WaiverView)]
public class WaiversController(IFinanceReportService reports) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(WaiverListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await reports.GetWaiversAsync(model.TermId, model.Page, cancellationToken);
        ModelState.Remove(nameof(model.TermId));
        model.TermId = model.Result.Term?.Id;
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.FinanceReportExport)]
    public async Task<IActionResult> Export(int termId, ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await reports.ExportWaiversAsync(termId, format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
