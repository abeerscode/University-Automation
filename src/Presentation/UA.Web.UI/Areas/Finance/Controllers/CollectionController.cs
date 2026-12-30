using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Finance;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Web.UI.Areas.Finance.Models;

namespace UA.Web.UI.Areas.Finance.Controllers;

/// <summary>What the bank booth and the gateway collected (FR-FIN-16).</summary>
[Area("Finance")]
[Authorize(Policy = Permissions.FinanceReportView)]
public class CollectionController(IFinanceReportService reports, IClock clock) : Controller
{
    [HttpGet]
    public Task<IActionResult> Index(CollectionViewModel model, CancellationToken cancellationToken) => ShowAsync(model, cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.FinanceReportExport)]
    public async Task<IActionResult> Export(CollectionViewModel model, ExportFormat format, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return await ShowAsync(model, cancellationToken);
        try
        {
            var file = await reports.ExportCollectionAsync(model.ToRequest(clock.Today), format, cancellationToken);
            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (BusinessRuleException)
        {
            return await ShowAsync(model, cancellationToken); // which names the problem
        }
    }

    private async Task<IActionResult> ShowAsync(CollectionViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(nameof(Index), model);
        var request = model.ToRequest(clock.Today);
        ModelState.Remove(nameof(model.From));
        ModelState.Remove(nameof(model.To));
        (model.From, model.To) = (request.From, request.To);
        try
        {
            model.Result = await reports.GetCollectionAsync(request, cancellationToken);
            var rows = model.Result.Rows;
            var page = ListPaging.PageFor(model.Page, rows.Count);
            model.Rows = new PagedResult<CollectionRowDto>([.. rows.Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)], page, ListPaging.PageSize, rows.Count);
        }
        catch (BusinessRuleException problem)
        {
            ModelState.AddModelError("", problem.Message);
        }

        return View(nameof(Index), model);
    }
}
