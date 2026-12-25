using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The offerings of each semester (FR-ACA-07, UR-19).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.OfferingView)]
public class OfferingsController(IOfferingService offerings) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(OfferingListViewModel model, CancellationToken cancellationToken)
    {
        model.Terms = await offerings.GetTermsAsync(cancellationToken);
        model.Term = model.Terms.FirstOrDefault(t => t.Id == model.TermId) ?? model.Terms.FirstOrDefault(t => t.IsPresent)
            ?? (model.Terms.Count > 0 ? model.Terms[0] : null);
        ModelState.Remove(nameof(model.TermId));
        model.TermId = model.Term?.Id;
        if (model.Term is not null)
            model.Result = await offerings.SearchAsync(new OfferingSearchRequest(
                model.Term.Id, model.DepartmentId, model.AdmissionYear, model.Text, model.Status, model.Page), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await offerings.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.OfferingManage)]
    public async Task<IActionResult> Generate(int termId, CancellationToken cancellationToken) =>
        View(await FillAsync(new GenerateOfferingsViewModel { TermId = termId }, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.OfferingManage)]
    public async Task<IActionResult> Generate(GenerateOfferingsViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        var added = await offerings.GenerateAsync(model.TermId, cancellationToken);
        TempData.SetMessage(added == 1 ? "1 offering is added." : $"{added} offerings are added.");
        return RedirectToAction(nameof(Index), new { model.TermId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.OfferingManage)]
    public async Task<IActionResult> Add(int termId, int? sectionId, CancellationToken cancellationToken)
    {
        ModelState.Clear();
        return View(await FillAsync(new AddOfferingViewModel { TermId = termId, SectionId = sectionId }, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.OfferingManage)]
    public async Task<IActionResult> Add(AddOfferingViewModel model, CancellationToken cancellationToken)
    {
        await FillAsync(model, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var id = await offerings.AddAsync(model.TermId, model.SectionId!.Value, model.CurriculumCourseId!.Value, cancellationToken);
        TempData.SetMessage("The offering is added.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.OfferingManage)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var offering = await offerings.GetAsync(id, cancellationToken);
        if (!offering.CanChange)
            return Forbid();
        return View(new CancelOfferingViewModel { OfferingId = id, RowVersion = offering.RowVersion, Offering = offering });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.OfferingManage)]
    public async Task<IActionResult> Cancel(CancelOfferingViewModel model, CancellationToken cancellationToken)
    {
        model.Offering = await offerings.GetAsync(model.OfferingId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await offerings.CancelAsync(model.OfferingId, model.RowVersion, model.Reason, cancellationToken);
        TempData.SetMessage("The offering is cancelled.");
        return RedirectToAction(nameof(Details), new { id = model.OfferingId });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.OfferingManage)]
    public async Task<IActionResult> Restore(int id, string rowVersion, CancellationToken cancellationToken)
    {
        await offerings.RestoreAsync(id, rowVersion, cancellationToken);
        TempData.SetMessage("The offering is active again.");
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<GenerateOfferingsViewModel> FillAsync(GenerateOfferingsViewModel model, CancellationToken cancellationToken)
    {
        model.Term = await FindTermAsync(model.TermId, cancellationToken);
        model.Plan = await offerings.GetPlanAsync(model.TermId, cancellationToken);
        return model;
    }

    private async Task<AddOfferingViewModel> FillAsync(AddOfferingViewModel model, CancellationToken cancellationToken)
    {
        model.Term = await FindTermAsync(model.TermId, cancellationToken);
        model.Options = await offerings.GetOptionsAsync(model.TermId, model.SectionId, cancellationToken);
        return model;
    }

    private async Task<OfferingTermDto> FindTermAsync(int termId, CancellationToken cancellationToken) =>
        (await offerings.GetTermsAsync(cancellationToken)).SingleOrDefault(t => t.Id == termId)
        ?? throw new NotFoundException("This semester has no published academic calendar. Choose one from the list.");
}
