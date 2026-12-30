using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Faculty;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Faculty.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Faculty.Controllers;

/// <summary>The teachers of the offerings (FR-FAC-05, FR-FAC-09, UR-19). Who sees the offerings sees their teachers.</summary>
[Area("Faculty")]
[Authorize(Policy = Permissions.OfferingView)]
public class OfferingTeachersController(IOfferingTeacherService teachers, IOfferingService offerings) : Controller
{
    [HttpGet]
    [Authorize(Policy = Permissions.OfferingTeacherManage)]
    public async Task<IActionResult> Index(OfferingTeacherListViewModel model, CancellationToken cancellationToken)
    {
        model.Terms = await offerings.GetTermsAsync(cancellationToken);
        var term = model.Terms.FirstOrDefault(t => t.Id == model.TermId) ?? model.Terms.FirstOrDefault(t => t.IsPresent)
            ?? (model.Terms.Count > 0 ? model.Terms[0] : null);
        ModelState.Remove(nameof(model.TermId));
        model.TermId = term?.Id;
        if (term is not null)
            model.Result = await teachers.SearchAsync(new OfferingTeacherSearchRequest(
                term.Id, null, model.AdmissionYear, model.Text, model.OnlyWithoutTeacher, model.Page), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await teachers.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.OfferingTeacherManage)]
    public async Task<IActionResult> Assign(int id, CancellationToken cancellationToken) =>
        View(await FillAsync(new AssignTeacherViewModel { OfferingId = id }, isNew: true, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.OfferingTeacherManage)]
    public async Task<IActionResult> Assign(AssignTeacherViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, isNew: false, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await teachers.AssignAsync(new AssignTeacherRequest(
            model.OfferingId, model.RowVersion, model.FacultyId!.Value, model.DivisionFor(model.FacultyId.Value), model.ApprovalReference), cancellationToken);
        return Done(model.OfferingId, "The teacher is assigned.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.OfferingTeacherManage)]
    public async Task<IActionResult> Divide(int id, CancellationToken cancellationToken)
    {
        var offering = await teachers.GetAsync(id, cancellationToken);
        return View(new DivideOfferingViewModel { OfferingId = id, RowVersion = offering.RowVersion, Offering = offering });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.OfferingTeacherManage)]
    public async Task<IActionResult> Divide(DivideOfferingViewModel model, CancellationToken cancellationToken)
    {
        model.Offering = await teachers.GetAsync(model.OfferingId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await teachers.DivideAsync(model.OfferingId, model.RowVersion, model.DivisionFor(TeacherChoices.NewTeacher), cancellationToken);
        return Done(model.OfferingId, "The division is saved.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.OfferingTeacherManage)]
    public async Task<IActionResult> Replace(int id, int assignmentId, CancellationToken cancellationToken) =>
        View(await FillAsync(new ReplaceTeacherViewModel { OfferingId = id, AssignmentId = assignmentId }, isNew: true, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.OfferingTeacherManage)]
    public async Task<IActionResult> Replace(ReplaceTeacherViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, isNew: false, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var id = await teachers.ReplaceAsync(new ReplaceTeacherRequest(
            model.AssignmentId, model.RowVersion, model.FacultyId!.Value, model.Reason, model.ApprovalReference), cancellationToken);
        return Done(id, "The new teacher has taken over.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.OfferingTeacherManage)]
    public async Task<IActionResult> End(int id, int assignmentId, CancellationToken cancellationToken) =>
        View(await FillAsync(new EndTeacherViewModel { OfferingId = id, AssignmentId = assignmentId }, isNew: true, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.OfferingTeacherManage)]
    public async Task<IActionResult> End(EndTeacherViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, isNew: false, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var id = await teachers.EndAsync(new EndTeacherRequest(
            model.AssignmentId, model.RowVersion, model.Reason, model.DivisionFor(TeacherChoices.NewTeacher)), cancellationToken);
        return Done(id, "The teacher is taken off the course.");
    }

    private async Task<AssignTeacherViewModel> FillAsync(AssignTeacherViewModel model, bool isNew, CancellationToken cancellationToken)
    {
        await LoadAsync(model, model.OfferingId, isNew, cancellationToken);
        model.Choices = await teachers.GetChoicesAsync(model.OfferingId, cancellationToken);
        return model;
    }

    private async Task<ReplaceTeacherViewModel> FillAsync(ReplaceTeacherViewModel model, bool isNew, CancellationToken cancellationToken)
    {
        await LoadAsync(model, model.OfferingId, isNew, cancellationToken);
        model.Teacher = Find(model.Offering!, model.AssignmentId);
        model.Choices = await teachers.GetChoicesAsync(model.OfferingId, cancellationToken);
        return model;
    }

    private async Task<EndTeacherViewModel> FillAsync(EndTeacherViewModel model, bool isNew, CancellationToken cancellationToken)
    {
        await LoadAsync(model, model.OfferingId, isNew, cancellationToken);
        model.Teacher = Find(model.Offering!, model.AssignmentId);
        return model;
    }

    private async Task LoadAsync(OfferingTeacherForm model, int offeringId, bool isNew, CancellationToken cancellationToken)
    {
        model.Offering = await teachers.GetAsync(offeringId, cancellationToken);
        if (isNew)
            model.RowVersion = model.Offering.RowVersion;
    }

    private static CurrentTeacherDto Find(OfferingTeachersDto offering, int assignmentId) =>
        offering.Current.SingleOrDefault(t => t.AssignmentId == assignmentId)
        ?? throw new NotFoundException("This person does not teach the course any more. Open the course again to see its teachers.");

    private RedirectToActionResult Done(int id, string message)
    {
        TempData.SetMessage(message);
        return RedirectToAction(nameof(Details), new { id });
    }
}
