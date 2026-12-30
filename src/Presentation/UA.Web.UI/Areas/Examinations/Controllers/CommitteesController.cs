using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Examinations;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Examinations.Models;
using UA.Web.UI.Infrastructure.Authorization;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>The examination committees (FR-EXM-02, BR-30).</summary>
[Area("Examinations")]
[Authorize]
public class CommitteesController(IExamCommitteeService committees) : Controller
{
    [HttpGet]
    [Authorize(Policy = Permissions.ExamCommitteeView)]
    public async Task<IActionResult> Index(CommitteeListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await committees.SearchAsync(model.TermId, model.DepartmentId, model.Page, cancellationToken);
        model.TermId = model.Result.Term?.Id;
        ModelState.Clear();
        return View(model);
    }

    /// <summary>Also for the members of the committee, who have no permission of their own.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.ExamCommittee)]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await committees.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.ExamCommitteeManage)]
    public async Task<IActionResult> Form(int batchId, int termId, CancellationToken cancellationToken) =>
        View(new FormCommitteeViewModel { BatchId = batchId, TermId = termId, Batch = await committees.GetFormAsync(batchId, termId, cancellationToken) });

    [HttpPost]
    [Authorize(Policy = Permissions.ExamCommitteeManage)]
    public async Task<IActionResult> Form(FormCommitteeViewModel model, CancellationToken cancellationToken)
    {
        model.Batch = await committees.GetFormAsync(model.BatchId, model.TermId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);
        var id = await committees.FormAsync(new FormCommitteeRequest(
            model.BatchId, model.TermId, model.ApprovalReference, model.Chairman!, [model.Internal1!, model.Internal2!, model.Internal3!], model.External!), cancellationToken);
        TempData.SetMessage("The committee is recorded. Its members see it from their next sign-in; the chairman then assigns the duties.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ExamCommitteeManage)]
    public async Task<IActionResult> Replace(int id, int memberId, CancellationToken cancellationToken)
    {
        var model = await FillAsync(new ReplaceMemberViewModel { Id = id, MemberId = memberId }, cancellationToken);
        model.RowVersion = model.Committee!.RowVersion;
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ExamCommitteeManage)]
    public async Task<IActionResult> Replace(ReplaceMemberViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);
        await committees.ReplaceAsync(new ReplaceMemberRequest(model.Id, model.RowVersion, model.MemberId, model.Person!, model.Cause!, model.Reason, model.ApprovalReference), cancellationToken);
        TempData.SetMessage("The member is replaced. The earlier member stays in the history.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    private async Task<ReplaceMemberViewModel> FillAsync(ReplaceMemberViewModel model, CancellationToken cancellationToken)
    {
        model.Committee = await committees.GetAsync(model.Id, cancellationToken);
        model.Member = model.Committee.Members.SingleOrDefault(m => m.Id == model.MemberId)
            ?? throw new NotFoundException("This person has left the committee already. Open the committee again.");
        model.People = await committees.GetSuccessorsAsync(model.Id, model.MemberId, cancellationToken);
        return model;
    }
}
