using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>
/// The objectives and outcomes of a curriculum version (FR-ACA-03). Who writes the curriculum writes them, also after its
/// approval; then a line is switched off instead of removed (BR-42).
/// </summary>
public partial class CurriculaController
{
    [HttpGet]
    public async Task<IActionResult> Outcomes(int id, CancellationToken cancellationToken) => View(await outcomes.GetAsync(id, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> CourseOutcomes(int id, int lineId, CancellationToken cancellationToken) =>
        View(await outcomes.GetCourseAsync(id, lineId, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Objective(int id, int? outcomeId, CancellationToken cancellationToken)
    {
        var all = await outcomes.GetAsync(id, cancellationToken);
        if (!all.Version.CanEdit)
            return Forbid();
        var line = outcomeId is null ? null : FindOutcome(all.Objectives, outcomeId.Value);
        return View(new ObjectiveViewModel
        {
            VersionId = id, RowVersion = all.Version.RowVersion, OutcomeId = outcomeId, Version = all.Version,
            Number = line?.Number ?? all.NextObjectiveNo, Description = line?.Description ?? ""
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> Objective(ObjectiveViewModel model, CancellationToken cancellationToken)
    {
        model.Version = (await outcomes.GetAsync(model.VersionId, cancellationToken)).Version;
        if (!ModelState.IsValid)
            return View(model);

        await outcomes.SaveObjectiveAsync(
            new SaveObjectiveRequest(model.VersionId, model.RowVersion, model.OutcomeId, model.Number!.Value, model.Description), cancellationToken);
        TempData.SetMessage($"PEO{model.Number} is saved.");
        return RedirectToAction(nameof(Outcomes), new { id = model.VersionId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> ProgramOutcome(int id, int? outcomeId, CancellationToken cancellationToken)
    {
        var all = await outcomes.GetAsync(id, cancellationToken);
        if (!all.Version.CanEdit)
            return Forbid();
        var line = outcomeId is null ? null : FindOutcome(all.ProgramOutcomes, outcomeId.Value);
        return View(new ProgramOutcomeViewModel
        {
            VersionId = id, RowVersion = all.Version.RowVersion, OutcomeId = outcomeId, Version = all.Version,
            Number = line?.Number ?? all.NextProgramOutcomeNo, Title = line?.Title ?? "", Description = line?.Description
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> ProgramOutcome(ProgramOutcomeViewModel model, CancellationToken cancellationToken)
    {
        model.Version = (await outcomes.GetAsync(model.VersionId, cancellationToken)).Version;
        if (!ModelState.IsValid)
            return View(model);

        await outcomes.SaveProgramOutcomeAsync(new SaveProgramOutcomeRequest(
            model.VersionId, model.RowVersion, model.OutcomeId, model.Number!.Value, model.Title, model.Description), cancellationToken);
        TempData.SetMessage($"PO{model.Number} is saved.");
        return RedirectToAction(nameof(Outcomes), new { id = model.VersionId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> CourseOutcome(int id, int lineId, int? outcomeId, CancellationToken cancellationToken)
    {
        var course = await outcomes.GetCourseAsync(id, lineId, cancellationToken);
        if (!course.Version.CanEdit)
            return Forbid();
        var line = outcomeId is null ? null : course.Outcomes.SingleOrDefault(o => o.Id == outcomeId) ?? throw OutcomeNotFound();
        return View(new CourseOutcomeViewModel
        {
            VersionId = id, RowVersion = course.Version.RowVersion, LineId = lineId, OutcomeId = outcomeId, Course = course,
            Number = line?.Number ?? course.NextNumber, Description = line?.Description ?? "",
            Mappings = [.. course.ProgramOutcomes.Select(o => new OutcomeMappingRow
            {
                ProgramOutcomeId = o.Id, Strength = line is not null && line.Strengths.TryGetValue(o.Id, out var strength) ? strength : null
            })]
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> CourseOutcome(CourseOutcomeViewModel model, CancellationToken cancellationToken)
    {
        model.Course = await outcomes.GetCourseAsync(model.VersionId, model.LineId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await outcomes.SaveCourseOutcomeAsync(new SaveCourseOutcomeRequest(
            model.VersionId, model.RowVersion, model.LineId, model.OutcomeId, model.Number!.Value, model.Description,
            [.. model.Mappings.Where(m => m.Strength is not null).Select(m => new OutcomeMapping(m.ProgramOutcomeId, m.Strength!.Value))]), cancellationToken);
        TempData.SetMessage($"CO{model.Number} of {model.Course.CourseCode} is saved.");
        return RedirectToAction(nameof(CourseOutcomes), new { id = model.VersionId, lineId = model.LineId });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> RemoveOutcome(int id, OutcomeKind kind, int outcomeId, int? lineId, CancellationToken cancellationToken)
    {
        var model = await DescribeAsync(new OutcomeLineViewModel { VersionId = id, Kind = kind, OutcomeId = outcomeId, LineId = lineId }, cancellationToken);
        model.RowVersion = model.Version!.RowVersion;
        return model.Version.CanEdit ? View(model) : Forbid();
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> RemoveOutcome(OutcomeLineViewModel model, CancellationToken cancellationToken)
    {
        await DescribeAsync(model, cancellationToken);
        if (!model.Version!.RemovesForGood && string.IsNullOrWhiteSpace(model.Reason))
            ModelState.AddModelError(nameof(model.Reason), $"Write why {model.Name} is switched off.");
        if (!ModelState.IsValid)
            return View(model);

        await outcomes.RemoveAsync(
            new OutcomeLineRequest(model.VersionId, model.RowVersion, model.Kind, model.OutcomeId, model.Reason), cancellationToken);
        TempData.SetMessage(model.Version.RemovesForGood ? $"{model.Name} is removed from the draft." : $"{model.Name} is switched off.");
        return BackToList(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CurriculumEdit)]
    public async Task<IActionResult> RestoreOutcome(int id, string rowVersion, OutcomeKind kind, int outcomeId, int? lineId, CancellationToken cancellationToken)
    {
        var model = await DescribeAsync(new OutcomeLineViewModel { VersionId = id, Kind = kind, OutcomeId = outcomeId, LineId = lineId }, cancellationToken);
        await outcomes.RestoreAsync(new OutcomeLineRequest(id, rowVersion, kind, outcomeId), cancellationToken);
        TempData.SetMessage($"{model.Name} is switched on again.");
        return BackToList(model);
    }

    private RedirectToActionResult BackToList(OutcomeLineViewModel model) => model.Kind == OutcomeKind.CourseOutcome
        ? RedirectToAction(nameof(CourseOutcomes), new { id = model.VersionId, lineId = model.LineId })
        : RedirectToAction(nameof(Outcomes), new { id = model.VersionId });

    /// <summary>Adds the version, the name and the text of the line that the page is about.</summary>
    private async Task<OutcomeLineViewModel> DescribeAsync(OutcomeLineViewModel model, CancellationToken cancellationToken)
    {
        if (model.Kind == OutcomeKind.CourseOutcome)
        {
            var course = await outcomes.GetCourseAsync(model.VersionId, model.LineId ?? 0, cancellationToken);
            var outcome = course.Outcomes.SingleOrDefault(o => o.Id == model.OutcomeId) ?? throw OutcomeNotFound();
            (model.Version, model.Name, model.Text) = (course.Version, $"CO{outcome.Number} of {course.CourseCode}", outcome.Description);
            return model;
        }

        var all = await outcomes.GetAsync(model.VersionId, cancellationToken);
        var isObjective = model.Kind == OutcomeKind.Objective;
        var line = FindOutcome(isObjective ? all.Objectives : all.ProgramOutcomes, model.OutcomeId);
        (model.Version, model.Name, model.Text) = (all.Version, $"{(isObjective ? "PEO" : "PO")}{line.Number}", line.Title ?? line.Description ?? "");
        return model;
    }

    private static OutcomeLineDto FindOutcome(IReadOnlyList<OutcomeLineDto> lines, int id) =>
        lines.SingleOrDefault(o => o.Id == id) ?? throw OutcomeNotFound();

    private static NotFoundException OutcomeNotFound() => new("This objective or outcome is not in the curriculum version. Open the version again.");
}
