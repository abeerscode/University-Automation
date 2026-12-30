using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Examinations;
using UA.Web.UI.Areas.Examinations.Models;
using UA.Web.UI.Infrastructure.Authorization;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>The own exam entry form of a student (FR-EXM-04, BR-33).</summary>
[Area("Examinations")]
[Authorize(Policy = Policies.OwnStudentPages)]
public class MyEntryFormController(IMyExamEntryService entries) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(new MyEntryFormViewModel { Entries = await entries.GetAsync(cancellationToken) });

    [HttpPost]
    public async Task<IActionResult> Index(MyEntryFormViewModel model, CancellationToken cancellationToken)
    {
        model.Entries = await entries.GetAsync(cancellationToken); // shown again when the form is refused
        if (!ModelState.IsValid)
            return View(model);
        await entries.SubmitAsync(model.ExamId, model.Courses, model.LateFine, cancellationToken);
        TempData.SetMessage("Your exam entry form is submitted. Pay its dues in time: overdue dues stop the admit card.");
        return RedirectToAction(nameof(Index));
    }
}
