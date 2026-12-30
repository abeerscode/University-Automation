using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Infrastructure.Authorization;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>Absences with a medical certificate: the Coordinator asks, the Chairman decides (FR-ACA-13, BR-10, UR-20, UR-23).</summary>
[Area("Academics")]
[Authorize(Policy = Policies.ExcusedAbsences)]
public class ExcusedAbsencesController(IExcusedAbsenceService excuses) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ExcusedAbsencesViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await excuses.ListAsync(model.State, model.Page, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await excuses.GetAsync(id, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Certificate(int id, CancellationToken cancellationToken)
    {
        var file = await excuses.OpenCertificateAsync(id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <param name="corrects">The revoked approval that the new request replaces.</param>
    [HttpGet]
    [Authorize(Policy = Permissions.ExcusedAbsenceRequest)]
    public async Task<IActionResult> Create(int? corrects, CancellationToken cancellationToken)
    {
        var model = new RequestExcuseViewModel { CorrectsId = corrects };
        if (corrects is { } id)
        {
            var wrong = await excuses.GetAsync(id, cancellationToken);
            (model.StudentId, model.From, model.To, model.EndorsedBy, model.EndorsedOn) = (wrong.StudentId, wrong.From, wrong.To, wrong.EndorsedBy, wrong.EndorsedOn);
        }

        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ExcusedAbsenceRequest)]
    public async Task<IActionResult> Create(RequestExcuseViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);
        using var content = new MemoryStream();
        await model.Certificate!.CopyToAsync(content, cancellationToken);
        var id = await excuses.RequestAsync(new ExcuseRequest(model.StudentId, model.From!.Value, model.To!.Value, model.EndorsedBy, model.EndorsedOn!.Value, model.CorrectsId),
            new FileUpload(model.Certificate.FileName, content.ToArray()), cancellationToken);
        TempData.SetMessage("The request is sent to the Chairman.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ExcusedAbsenceRequest)]
    public Task<IActionResult> Withdraw(int id, CancellationToken cancellationToken) => ShowAsync(id, nameof(Withdraw), cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.ExcusedAbsenceRequest)]
    public async Task<IActionResult> Withdraw(DecideExcuseViewModel model, CancellationToken cancellationToken)
    {
        model.Request = await excuses.GetAsync(model.Id, cancellationToken);
        await excuses.WithdrawAsync(model.Id, model.RowVersion, cancellationToken);
        return Done(model.Id, "The request is withdrawn.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ExcusedAbsenceApprove)]
    public Task<IActionResult> Approve(int id, CancellationToken cancellationToken) => ShowAsync(id, nameof(Approve), cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.ExcusedAbsenceApprove)]
    public async Task<IActionResult> Approve(DecideExcuseViewModel model, CancellationToken cancellationToken)
    {
        model.Request = await excuses.GetAsync(model.Id, cancellationToken);
        if (string.IsNullOrWhiteSpace(model.ApprovalNo))
            ModelState.AddModelError(nameof(model.ApprovalNo), "Enter the reference number of the written approval.");
        if (!ModelState.IsValid)
            return View(model);
        await excuses.ApproveAsync(model.Id, model.RowVersion, model.ApprovalNo!, cancellationToken);
        return Done(model.Id, "The absence is excused. Classes missed on these days are left out of the percentage.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ExcusedAbsenceApprove)]
    public Task<IActionResult> Refuse(int id, CancellationToken cancellationToken) => ShowAsync(id, nameof(Refuse), cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.ExcusedAbsenceApprove)]
    public async Task<IActionResult> Refuse(DecideExcuseViewModel model, CancellationToken cancellationToken)
    {
        if (!await CheckReasonAsync(model, cancellationToken))
            return View(model);
        await excuses.RefuseAsync(model.Id, model.RowVersion, model.Reason!, cancellationToken);
        return Done(model.Id, "The request is refused.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ExcusedAbsenceApprove)]
    public Task<IActionResult> Revoke(int id, CancellationToken cancellationToken) => ShowAsync(id, nameof(Revoke), cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.ExcusedAbsenceApprove)]
    public async Task<IActionResult> Revoke(DecideExcuseViewModel model, CancellationToken cancellationToken)
    {
        if (!await CheckReasonAsync(model, cancellationToken))
            return View(model);
        await excuses.RevokeAsync(model.Id, model.RowVersion, model.Reason!, cancellationToken);
        return Done(model.Id, "The approval is taken back. The absences count again.");
    }

    private async Task<IActionResult> ShowAsync(int id, string view, CancellationToken cancellationToken)
    {
        var request = await excuses.GetAsync(id, cancellationToken);
        return View(view, new DecideExcuseViewModel { Id = id, RowVersion = request.RowVersion, Request = request });
    }

    private async Task<bool> CheckReasonAsync(DecideExcuseViewModel model, CancellationToken cancellationToken)
    {
        model.Request = await excuses.GetAsync(model.Id, cancellationToken);
        if (string.IsNullOrWhiteSpace(model.Reason))
            ModelState.AddModelError(nameof(model.Reason), "Enter the reason.");
        return ModelState.IsValid;
    }

    private RedirectToActionResult Done(int id, string message)
    {
        TempData.SetMessage(message);
        return RedirectToAction(nameof(Details), new { id });
    }
}
