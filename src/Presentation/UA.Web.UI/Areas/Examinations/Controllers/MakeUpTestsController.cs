using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Examinations;
using UA.Framework.Security;
using UA.Web.UI.Areas.Examinations.Models;
using UA.Web.UI.Infrastructure.Authorization;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>Make-up tests: the Coordinator asks, the Chairman decides (FR-EXM-12, BR-16, UR-20, UR-23).</summary>
[Area("Examinations")]
[Authorize(Policy = Policies.MakeUpTests)]
public class MakeUpTestsController(IMakeUpTestService makeUps) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(MakeUpTestsViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await makeUps.ListAsync(model.State, model.Page, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await makeUps.GetAsync(id, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Evidence(int id, CancellationToken cancellationToken)
    {
        var file = await makeUps.OpenEvidenceAsync(id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <param name="studentId">Null while the student is still to be chosen.</param>
    [HttpGet]
    [Authorize(Policy = Permissions.MakeUpTestRequest)]
    public async Task<IActionResult> Create(string? studentId, CancellationToken cancellationToken)
    {
        ModelState.Clear();
        var model = new RequestMakeUpViewModel { StudentId = studentId };
        if (!string.IsNullOrWhiteSpace(studentId))
            model.Missed = await makeUps.FindMissedAsync(studentId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.MakeUpTestRequest)]
    public async Task<IActionResult> Create(RequestMakeUpViewModel model, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(model.StudentId))
            model.Missed = await makeUps.FindMissedAsync(model.StudentId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);
        FileUpload? evidence = null;
        if (model.Evidence is { } file)
        {
            using var content = new MemoryStream();
            await file.CopyToAsync(content, cancellationToken);
            evidence = new FileUpload(file.FileName, content.ToArray());
        }

        var id = await makeUps.RequestAsync(new RequestMakeUpRequest(model.StudentId!, model.AssessmentId!.Value, model.Cause!, evidence), cancellationToken);
        TempData.SetMessage("The request is sent to the Chairman.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.MakeUpTestApprove)]
    public Task<IActionResult> Approve(int id, CancellationToken cancellationToken) => ShowAsync(id, nameof(Approve), cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.MakeUpTestApprove)]
    public async Task<IActionResult> Approve(DecideMakeUpViewModel model, CancellationToken cancellationToken)
    {
        model.Request = await makeUps.GetAsync(model.Id, cancellationToken);
        if (string.IsNullOrWhiteSpace(model.ApprovalNo))
            ModelState.AddModelError(nameof(model.ApprovalNo), "Enter the reference number of the written approval.");
        if (!ModelState.IsValid)
            return View(model);
        await makeUps.ApproveAsync(model.Id, model.RowVersion, model.ApprovalNo!, cancellationToken);
        return Done(model.Id, "The make-up test is approved. The teacher of the course can enter its marks.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.MakeUpTestApprove)]
    public Task<IActionResult> Refuse(int id, CancellationToken cancellationToken) => ShowAsync(id, nameof(Refuse), cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.MakeUpTestApprove)]
    public async Task<IActionResult> Refuse(DecideMakeUpViewModel model, CancellationToken cancellationToken)
    {
        model.Request = await makeUps.GetAsync(model.Id, cancellationToken);
        if (string.IsNullOrWhiteSpace(model.Reason))
            ModelState.AddModelError(nameof(model.Reason), "Enter the reason.");
        if (!ModelState.IsValid)
            return View(model);
        await makeUps.RefuseAsync(model.Id, model.RowVersion, model.Reason!, cancellationToken);
        return Done(model.Id, "The request is refused.");
    }

    private async Task<IActionResult> ShowAsync(int id, string view, CancellationToken cancellationToken)
    {
        var request = await makeUps.GetAsync(id, cancellationToken);
        return View(view, new DecideMakeUpViewModel { Id = id, RowVersion = request.RowVersion, Request = request });
    }

    private RedirectToActionResult Done(int id, string message)
    {
        TempData.SetMessage(message);
        return RedirectToAction(nameof(Details), new { id });
    }
}
