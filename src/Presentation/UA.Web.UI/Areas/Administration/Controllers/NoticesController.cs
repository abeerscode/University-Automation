using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Framework.Security;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>Writing and approving notices (FR-SEC-10). The readers use the public controller of the same name.</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.NoticeEdit)]
public class NoticesController(INoticeService notices) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(NoticeListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await notices.ListAsync(model.Status, model.Page, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var notice = await notices.GetAsync(id, cancellationToken);
        if (notice.Delivery?.IsRunning == true)
            Response.Headers["Refresh"] = "5"; // SR-15: the progress is never older than 5 seconds
        return View(notice);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id, CancellationToken cancellationToken)
    {
        if (id is not { } noticeId)
            return View(new EditNoticeViewModel());

        var notice = await notices.GetAsync(noticeId, cancellationToken);
        if (!notice.MayChange)
            return RedirectToAction(nameof(Details), new { id });

        var latest = notice.Versions[0];
        return View(new EditNoticeViewModel
        {
            NoticeId = noticeId,
            LatestVersionId = latest.Id,
            RowVersion = latest.RowVersion,
            Title = latest.Title,
            Body = latest.Body,
            DepartmentId = latest.DepartmentId,
            IsPublic = latest.IsPublic,
            ExpiresOn = latest.ExpiresOn
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditNoticeViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var id = await notices.SaveAsync(new SaveNoticeRequest(model.NoticeId, model.LatestVersionId, model.RowVersion, model.Title,
            model.Body, model.DepartmentId, model.IsPublic, model.ExpiresOn, model.Submit), cancellationToken);
        TempData.SetMessage(!model.Submit ? "The draft is saved. Nobody else sees it until you publish it."
            : model.IsPublic ? "The notice waits for approval by another person."
            : "The notice is published. The messages go out in the next minutes.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.NoticeApprove)]
    public async Task<IActionResult> Decide(int id, CancellationToken cancellationToken)
    {
        var notice = await notices.GetAsync(id, cancellationToken);
        if (!notice.MayDecide)
            return RedirectToAction(nameof(Details), new { id });

        var version = notice.Versions[0];
        return View(new DecideNoticeViewModel
        {
            NoticeId = id,
            VersionId = version.Id,
            Title = version.Title,
            Body = version.Body,
            Audience = version.DepartmentName ?? "The whole university"
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.NoticeApprove)]
    public async Task<IActionResult> Decide(DecideNoticeViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await notices.DecideAsync(new NoticeDecision(model.NoticeId, model.VersionId, model.Approve, model.Note), cancellationToken);
        TempData.SetMessage(model.Approve
            ? "The notice is published. The messages go out in the next minutes."
            : "The notice is rejected. The author sees your note and can write a new version.");
        return RedirectToAction(nameof(Details), new { id = model.NoticeId });
    }

    [HttpGet]
    public async Task<IActionResult> Withdraw(int id, CancellationToken cancellationToken) =>
        View(new WithdrawNoticeViewModel { Id = id, Title = (await notices.GetAsync(id, cancellationToken)).Versions[0].Title });

    [HttpPost]
    public async Task<IActionResult> Withdraw(WithdrawNoticeViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await notices.WithdrawAsync(model.Id, model.Reason, cancellationToken);
        TempData.SetMessage("The notice is withdrawn. Readers no longer see it.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }
}
