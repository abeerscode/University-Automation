using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Common;
using UA.Framework.Security;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>Decisions taken on paper (FR-SEC-09, BR-41).</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.ApprovalView)]
public class ApprovalsController(IApprovalRecordService approvals) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ApprovalListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await approvals.SearchAsync(new ApprovalSearchRequest(model.Text, model.Type, model.Page), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) =>
        View(await approvals.GetAsync(id, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Scan(int id, CancellationToken cancellationToken)
    {
        var file = await approvals.OpenScanAsync(id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ApprovalRecord)]
    public IActionResult Create() => View(new ApprovalViewModel().WithEmptyLines());

    [HttpPost]
    [Authorize(Policy = Permissions.ApprovalRecord)]
    public async Task<IActionResult> Create(ApprovalViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model.WithEmptyLines());

        var id = await approvals.RecordAsync(await model.ToRequestAsync(cancellationToken), cancellationToken);
        TempData.SetMessage("The decision is recorded. Use its reference number where the system asks for an approval.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ApprovalRecord)]
    public async Task<IActionResult> Correct(int id, CancellationToken cancellationToken)
    {
        var wrong = await approvals.GetAsync(id, cancellationToken);
        return View(new CorrectApprovalViewModel
        {
            Id = id,
            WrongReferenceNo = wrong.Record.ReferenceNo,
            ReferenceNo = wrong.Record.ReferenceNo,
            TypeCode = wrong.TypeCode,
            BodyCode = wrong.BodyCode,
            DepartmentId = wrong.DepartmentId,
            ApproverName = wrong.ApproverName,
            DecisionDate = wrong.Record.DecisionDate,
            Subject = wrong.Record.Subject,
            Scope = wrong.Scope,
            DepartmentIds = [.. wrong.DepartmentIds],
            Lines = [.. wrong.Lines.Select(l => new ApprovalLineViewModel { UserName = l.UserName, RoleCode = l.RoleCode, DepartmentId = l.DepartmentId })]
        }.WithEmptyLines());
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ApprovalRecord)]
    public async Task<IActionResult> Correct(CorrectApprovalViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model.WithEmptyLines());

        var id = await approvals.CorrectAsync(model.Id, model.Reason, await model.ToRequestAsync(cancellationToken), cancellationToken);
        TempData.SetMessage("The correction is recorded. The wrong record stays in the list, marked as corrected.");
        return RedirectToAction(nameof(Details), new { id });
    }
}
