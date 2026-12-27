using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Administration;
using UA.Framework.Security;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>The import of the running batches before go-live (FR-SEC-14).</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.ImportRun)]
public class ImportsController(IImportService imports) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ImportListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await imports.SearchAsync(new ImportSearchRequest(model.Type, model.Page), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public IActionResult Create(string? type) => View(new ImportFileViewModel { Type = type ?? "" });

    [HttpPost]
    public async Task<IActionResult> Create(ImportFileViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var id = await imports.UploadAsync(await model.ToRequestAsync(cancellationToken), cancellationToken);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Template(string type, ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await imports.GetTemplateAsync(type, format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken, int page = 1) =>
        View(await imports.GetAsync(id, page, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> SourceFile(int id, CancellationToken cancellationToken)
    {
        var file = await imports.OpenFileAsync(id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost]
    public async Task<IActionResult> Run(int id, string rowVersion, CancellationToken cancellationToken)
    {
        if (await imports.RunAsync(id, rowVersion, cancellationToken))
            TempData.SetMessage("All rows are imported. Compare the numbers below with the official lists.");
        else
            TempData.SetMessage("Warning: The data in the system changed after the check, and rows of this file no longer fit. Nothing was imported.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Reconcile(CancellationToken cancellationToken) => View(await imports.ReconcileAsync(cancellationToken));
}
