using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>
/// The curriculum versions (FR-ACA-02). The department writes a draft; the Registrar records the Academic Council's approval.
/// Withdrawing needs either right, so that action relies on the Facade's check behind the reading policy. A form opens only
/// when the Facade says the user may use it on this version; the Facade checks again on every post (SR-04).
/// </summary>
[Area("Academics")]
[Authorize(Policy = Permissions.CurriculumView)]
public partial class CurriculaController(ICurriculumService curricula, IOutcomeService outcomes) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CurriculumListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await curricula.SearchAsync(new CurriculumSearchRequest(model.DepartmentId, model.Status, model.Page), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await curricula.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        View(new CreateCurriculumViewModel { Options = await curricula.GetCreateOptionsAsync(cancellationToken) });

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Create(CreateCurriculumViewModel model, CancellationToken cancellationToken)
    {
        model.Options = await curricula.GetCreateOptionsAsync(cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var id = await curricula.CreateAsync(new CreateCurriculumRequest(model.ProgramId!.Value, model.EffectiveFromYear!.Value, model.CopyFromVersionId), cancellationToken);
        TempData.SetMessage("The draft is made. Add its courses, year by year.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Year(int id, CancellationToken cancellationToken)
    {
        var version = await curricula.GetAsync(id, cancellationToken);
        if (!version.CanEdit)
            return Forbid();
        return View(new CurriculumYearViewModel
        {
            VersionId = id, RowVersion = version.RowVersion, EffectiveFromYear = version.EffectiveFromYear, Version = version
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Year(CurriculumYearViewModel model, CancellationToken cancellationToken)
    {
        model.Version = await curricula.GetAsync(model.VersionId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await curricula.ChangeYearAsync(new ChangeCurriculumYearRequest(model.VersionId, model.RowVersion, model.EffectiveFromYear!.Value), cancellationToken);
        TempData.SetMessage("The first admission year is saved.");
        return RedirectToAction(nameof(Details), new { id = model.VersionId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Course(int id, int? lineId, CancellationToken cancellationToken)
    {
        var version = await curricula.GetAsync(id, cancellationToken);
        if (!version.CanEdit)
            return Forbid();
        var model = new CurriculumCourseViewModel { VersionId = id, RowVersion = version.RowVersion, LineId = lineId };
        if (lineId is not null)
        {
            var line = FindLine(version, lineId.Value);
            model.CourseCode = line.CourseCode;
            model.Title = line.Title;
            model.Credits = line.Credits;
            model.YearNo = line.YearNo;
            model.SemesterNo = line.SemesterNo;
            model.DurationSemesters = line.DurationSemesters;
            model.MarkSchemeId = line.MarkSchemeId;
        }
        return View(await DescribeAsync(model, version, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Course(CurriculumCourseViewModel model, CancellationToken cancellationToken)
    {
        await DescribeAsync(model, await curricula.GetAsync(model.VersionId, cancellationToken), cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await curricula.SaveCourseAsync(new SaveCurriculumCourseRequest(
            model.VersionId, model.RowVersion, model.LineId, model.CourseCode, model.Title, model.Credits!.Value, model.YearNo,
            model.SemesterNo, model.DurationSemesters, model.MarkSchemeId!.Value), cancellationToken);
        TempData.SetMessage(model.LineId is null ? $"{model.CourseCode.Trim()} is added." : $"{model.CourseCode.Trim()} is saved.");
        return RedirectToAction(nameof(Details), new { id = model.VersionId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Prerequisites(int id, int lineId, CancellationToken cancellationToken)
    {
        var version = await curricula.GetAsync(id, cancellationToken);
        if (!version.CanEdit)
            return Forbid();
        return View(new CurriculumPrerequisitesViewModel
        {
            VersionId = id, RowVersion = version.RowVersion, LineId = lineId, Version = version,
            RequiredLineIds = [.. FindLine(version, lineId).Prerequisites.Select(p => p.LineId)]
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Prerequisites(CurriculumPrerequisitesViewModel model, CancellationToken cancellationToken)
    {
        model.Version = await curricula.GetAsync(model.VersionId, cancellationToken);
        await curricula.SetPrerequisitesAsync(new SetPrerequisitesRequest(model.VersionId, model.RowVersion, model.LineId, model.RequiredLineIds), cancellationToken);
        TempData.SetMessage($"The prerequisites of {FindLine(model.Version, model.LineId).CourseCode} are saved.");
        return RedirectToAction(nameof(Details), new { id = model.VersionId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Remove(int id, int lineId, CancellationToken cancellationToken)
    {
        var version = await curricula.GetAsync(id, cancellationToken);
        if (!version.CanEdit)
            return Forbid();
        FindLine(version, lineId);
        return View(new RemoveCurriculumCourseViewModel { VersionId = id, RowVersion = version.RowVersion, LineId = lineId, Version = version });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Remove(RemoveCurriculumCourseViewModel model, CancellationToken cancellationToken)
    {
        model.Version = await curricula.GetAsync(model.VersionId, cancellationToken);
        var code = FindLine(model.Version, model.LineId).CourseCode;
        await curricula.RemoveCourseAsync(new RemoveCurriculumCourseRequest(model.VersionId, model.RowVersion, model.LineId), cancellationToken);
        TempData.SetMessage($"{code} is removed from the draft.");
        return RedirectToAction(nameof(Details), new { id = model.VersionId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumApprove)]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        var version = await curricula.GetAsync(id, cancellationToken);
        if (!version.CanApprove)
            return Forbid();
        return View(new ApproveCurriculumViewModel { VersionId = id, RowVersion = version.RowVersion, Version = version });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumApprove)]
    public async Task<IActionResult> Approve(ApproveCurriculumViewModel model, CancellationToken cancellationToken)
    {
        model.Version = await curricula.GetAsync(model.VersionId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await curricula.ApproveAsync(new ApproveCurriculumRequest(model.VersionId, model.RowVersion, model.ReferenceNo), cancellationToken);
        TempData.SetMessage($"Version {model.Version.VersionNo} of {model.Version.ProgramCode} is approved. Batches admitted from {model.Version.EffectiveFromYear} follow it.");
        return RedirectToAction(nameof(Details), new { id = model.VersionId });
    }

    [HttpGet]
    public async Task<IActionResult> Withdraw(int id, CancellationToken cancellationToken)
    {
        var version = await curricula.GetAsync(id, cancellationToken);
        if (!version.CanWithdraw)
            return Forbid();
        return View(new WithdrawCurriculumViewModel { VersionId = id, RowVersion = version.RowVersion, Version = version });
    }

    [HttpPost]
    public async Task<IActionResult> Withdraw(WithdrawCurriculumViewModel model, CancellationToken cancellationToken)
    {
        model.Version = await curricula.GetAsync(model.VersionId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await curricula.WithdrawAsync(new WithdrawCurriculumRequest(model.VersionId, model.RowVersion, model.Reason), cancellationToken);
        TempData.SetMessage($"Version {model.Version.VersionNo} of {model.Version.ProgramCode} is withdrawn. It stays readable.");
        return RedirectToAction(nameof(Details), new { id = model.VersionId });
    }

    private async Task<CurriculumCourseViewModel> DescribeAsync(CurriculumCourseViewModel model, CurriculumVersionDto version, CancellationToken cancellationToken)
    {
        model.Version = version;
        model.MarkSchemes = await curricula.GetMarkSchemesAsync(version.Id, cancellationToken);
        return model;
    }

    private static CurriculumCourseDto FindLine(CurriculumVersionDto version, int lineId) =>
        version.Semesters.SelectMany(s => s.Courses).SingleOrDefault(c => c.Id == lineId)
        ?? throw new UA.Framework.Exceptions.NotFoundException("This course is not in the curriculum version. Open the version again.");
}
