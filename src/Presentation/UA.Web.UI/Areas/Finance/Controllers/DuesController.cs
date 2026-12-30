using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Finance;
using UA.Framework.Security;
using UA.Web.UI.Areas.Finance.Models;

namespace UA.Web.UI.Areas.Finance.Controllers;

/// <summary>Who owes what; a Chairman sees the own department (FR-FIN-16, SR-04).</summary>
[Area("Finance")]
[Authorize(Policy = Permissions.DueView)]
public class DuesController(IFinanceReportService reports) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DuesViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await reports.GetDuesAsync(model.ToRequest(), cancellationToken);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.DueExport)]
    public async Task<IActionResult> Export(DuesViewModel model, ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await reports.ExportDuesAsync(model.ToRequest(), format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
