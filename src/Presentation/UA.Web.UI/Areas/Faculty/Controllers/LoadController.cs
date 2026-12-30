using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Faculty;
using UA.Framework.Security;
using UA.Web.UI.Areas.Faculty.Models;

namespace UA.Web.UI.Areas.Faculty.Controllers;

/// <summary>The teaching load and the examination duties per teacher and semester (FR-FAC-11).</summary>
[Area("Faculty")]
[Authorize(Policy = Permissions.LoadView)]
public class LoadController(ITeachingLoadService loads) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(LoadViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await loads.SearchAsync(new TeachingLoadRequest(model.TermId, model.DepartmentId, model.Text, model.Page), cancellationToken);
        ModelState.Remove(nameof(model.TermId));
        model.TermId = model.Result.Term?.Id;
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.LoadExport)]
    public async Task<IActionResult> Export(int termId, int? departmentId, string? text, ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await loads.ExportAsync(new TeachingLoadRequest(termId, departmentId, text), format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
