using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Faculty;
using UA.Framework.Security;
using UA.Web.UI.Areas.Faculty.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Faculty.Controllers;

/// <summary>The mentor of each section (FR-FAC-10).</summary>
[Area("Faculty")]
[Authorize(Policy = Permissions.MentorManage)]
public class MentorsController(IMentorService mentors) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken, int page = 1) => View(await mentors.ListAsync(page, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Assign(int id, CancellationToken cancellationToken)
    {
        var mentor = await mentors.GetAsync(id, cancellationToken);
        return View(new AssignMentorViewModel { SectionId = id, RowVersion = mentor.Section.RowVersion, Mentor = mentor });
    }

    [HttpPost]
    public async Task<IActionResult> Assign(AssignMentorViewModel model, CancellationToken cancellationToken)
    {
        model.Mentor = await mentors.GetAsync(model.SectionId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await mentors.AssignAsync(model.SectionId, model.RowVersion, model.FacultyId!.Value, model.Reason, cancellationToken);
        TempData.SetMessage("The mentor is assigned. The role Mentor holds from the next sign-in.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> End(int id, CancellationToken cancellationToken)
    {
        var mentor = await mentors.GetAsync(id, cancellationToken);
        return View(new EndMentorViewModel { SectionId = id, RowVersion = mentor.Section.RowVersion, Mentor = mentor });
    }

    [HttpPost]
    public async Task<IActionResult> End(EndMentorViewModel model, CancellationToken cancellationToken)
    {
        model.Mentor = await mentors.GetAsync(model.SectionId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await mentors.EndAsync(model.SectionId, model.RowVersion, model.Reason, cancellationToken);
        TempData.SetMessage("The section has no mentor now.");
        return RedirectToAction(nameof(Index));
    }
}
