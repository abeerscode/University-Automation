using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Examinations;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Examinations.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>The setters, examiners and tabulators that the chairman of a committee assigns (FR-EXM-03, BR-31, BR-32).</summary>
[Area("Examinations")]
[Authorize(Policy = Permissions.ExamDutyAssign)]
public class DutiesController(IExamDutyService duties, IExamCommitteeService committees) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Assign(int id, int? courseId, string type, CancellationToken cancellationToken)
    {
        var form = await duties.GetFormAsync(id, courseId, type, cancellationToken);
        return View(new AssignDutyViewModel { Id = id, CourseId = courseId, Type = type, RowVersion = form.Committee.RowVersion, Form = form });
    }

    [HttpPost]
    public async Task<IActionResult> Assign(AssignDutyViewModel model, CancellationToken cancellationToken)
    {
        model.Form = await duties.GetFormAsync(model.Id, model.CourseId, model.Type, cancellationToken);
        if (model.Form.Course is { HasTwoParts: true } && string.IsNullOrEmpty(model.Part))
            ModelState.AddModelError(nameof(model.Part), "Choose the part of the paper.");
        if (!ModelState.IsValid)
            return View(model);
        await duties.AssignAsync(new AssignDutyRequest(model.Id, model.RowVersion, model.CourseId, model.Type, model.Part, model.SectionId, model.Person!), cancellationToken);
        TempData.SetMessage($"The {ExamText.Duty(model.Type).ToLowerInvariant()} is assigned and gets a message.");
        return ToCommittee(model.Id);
    }

    [HttpGet]
    public Task<IActionResult> CourseTeachers(int id, CancellationToken cancellationToken) => ShowAsync(id, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> CourseTeachers(CommitteeActionViewModel model, CancellationToken cancellationToken)
    {
        model.Committee = await committees.GetAsync(model.Id, cancellationToken);
        var count = await duties.AssignCourseTeachersAsync(model.Id, model.RowVersion, cancellationToken);
        TempData.SetMessage($"{count} {(count == 1 ? "duty is" : "duties are")} assigned to the course teachers, who get a message.");
        return ToCommittee(model.Id);
    }

    [HttpGet]
    public Task<IActionResult> Courses(int id, CancellationToken cancellationToken) => ShowAsync(id, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> Courses(CommitteeActionViewModel model, CancellationToken cancellationToken)
    {
        model.Committee = await committees.GetAsync(model.Id, cancellationToken);
        await duties.RefreshCoursesAsync(model.Id, model.RowVersion, cancellationToken);
        TempData.SetMessage("The courses of the committee are up to date.");
        return ToCommittee(model.Id);
    }

    [HttpGet]
    public async Task<IActionResult> End(int id, int dutyId, CancellationToken cancellationToken)
    {
        var model = await FillAsync(new EndDutyViewModel { Id = id, DutyId = dutyId }, cancellationToken);
        model.RowVersion = model.Committee!.RowVersion;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> End(EndDutyViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);
        await duties.EndAsync(model.Id, model.RowVersion, model.DutyId, model.Reason, cancellationToken);
        TempData.SetMessage("The duty has ended. Assign somebody else where it is needed.");
        return ToCommittee(model.Id);
    }

    private async Task<IActionResult> ShowAsync(int id, CancellationToken cancellationToken)
    {
        var committee = await committees.GetAsync(id, cancellationToken);
        return committee.CanAssign ? View(new CommitteeActionViewModel { Id = id, RowVersion = committee.RowVersion, Committee = committee }) : ToCommittee(id);
    }

    private async Task<EndDutyViewModel> FillAsync(EndDutyViewModel model, CancellationToken cancellationToken)
    {
        model.Committee = await committees.GetAsync(model.Id, cancellationToken);
        model.Course = model.Committee.Courses.SingleOrDefault(c => c.Duties.Any(d => d.Id == model.DutyId));
        model.Duty = (model.Course?.Duties ?? model.Committee.Tabulators).SingleOrDefault(d => d.Id == model.DutyId)
            ?? throw new NotFoundException("This duty has ended already. Open the committee again.");
        return model;
    }

    private RedirectToActionResult ToCommittee(int id) => RedirectToAction("Details", "Committees", new { id });
}
