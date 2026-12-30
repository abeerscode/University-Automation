using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Examinations;
using UA.Framework.Security;
using UA.Web.UI.Areas.Examinations.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>Who has submitted the exam entry form (FR-EXM-04).</summary>
[Area("Examinations")]
[Authorize(Policy = Permissions.ExamEntryView)]
public class EntryFormsController(IExamEntryService entries) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(EntryFormListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await entries.SearchAsync(new ExamEntrySearchRequest(model.ExamId, model.DepartmentId, model.State, model.Text, model.Page), cancellationToken);
        model.ExamId = model.Result.Exam?.Id;
        ModelState.Clear();
        return View(model);
    }
}
