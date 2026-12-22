using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Administration;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Web.UI.Areas.Administration.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>The audit log, read-only (FR-SEC-07, NFR-SEC-06).</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.AuditView)]
public class AuditLogController(IAuditLogService auditLog, IClock clock) : Controller
{
    private const int FirstViewDays = 30;

    [HttpGet]
    public async Task<IActionResult> Index(AuditLogViewModel model, CancellationToken cancellationToken)
    {
        if (Request.Query.Count == 0)
            model.From = clock.Today.AddDays(-FirstViewDays);

        model.EntityNames = await auditLog.GetEntityNamesAsync(cancellationToken);
        model.Result = await auditLog.SearchAsync(new AuditSearchRequest(
            model.From, model.To, model.Module, model.Person, model.Entity, model.Key, model.Page), cancellationToken);
        return View(model);
    }

    /// <summary>
    /// The entries of the filters as Excel or CSV (FR-SEC-12). The filters come as plain values, so that a refused export shows
    /// the message page with the cause and the fix.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Permissions.AuditExport)]
    public async Task<IActionResult> Export(
        DateOnly? from, DateOnly? to, string? module, string? person, string? entity, string? key, ExportFormat format,
        CancellationToken cancellationToken)
    {
        var file = await auditLog.ExportAsync(
            new AuditSearchRequest(from, to, module, person, entity, key, PageNumber: 1), format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) =>
        View(await auditLog.GetAsync(id, cancellationToken));
}
