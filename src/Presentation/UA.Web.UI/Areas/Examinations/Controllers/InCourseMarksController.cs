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

/// <summary>The in-course marks of the courses that the signed-in teacher teaches (FR-EXM-12, FR-FAC-07, FR-FAC-08). The Facade checks who teaches what.</summary>
[Area("Examinations")]
[Authorize(Policy = Permissions.InCourseMarkEnter)]
public class InCourseMarksController(IInCourseMarkService marks) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? termId, CancellationToken cancellationToken) => View(await marks.GetMineAsync(termId, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Course(int offeringId, CancellationToken cancellationToken) => View(await marks.GetCourseAsync(offeringId, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Sheet(MarkSheetViewModel model, CancellationToken cancellationToken)
    {
        ModelState.Clear();
        model.Sheet = await marks.GetSheetAsync(model.Key, cancellationToken);
        model.RowVersion = model.Sheet.Assessment.RowVersion;
        model.Rows = [.. model.Sheet.Students.Select(s => new MarkRowViewModel { StudentId = s.StudentId, Marks = s.Marks, IsAbsent = s.IsAbsent })];
        return View(model);
    }

    [HttpPost]
    [ActionName("Sheet")]
    [RequestFormLimits(ValueCountLimit = 4096)]
    public async Task<IActionResult> Save(MarkSheetViewModel model, CancellationToken cancellationToken)
    {
        model.Sheet = await marks.GetSheetAsync(model.Key, cancellationToken);
        if (!ModelState.IsValid)
            return View(nameof(Sheet), model);
        await marks.SaveMarksAsync(new SaveMarksRequest(model.Key, model.RowVersion ?? "", [.. model.Rows.Select(r => new MarkEntry(r.StudentId, r.Marks, r.IsAbsent))]), cancellationToken);
        TempData.SetMessage("The marks are saved. The students see them now.");
        return RedirectToAction(nameof(Course), new { model.OfferingId });
    }

    [HttpGet]
    public async Task<IActionResult> Template(MarkSheetViewModel model, CancellationToken cancellationToken)
    {
        var file = await marks.GetTemplateAsync(model.Key, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    public async Task<IActionResult> Import(MarkImportViewModel model, CancellationToken cancellationToken)
    {
        ModelState.Clear();
        model.Sheet = await marks.GetSheetAsync(model.Key, cancellationToken);
        model.RowVersion = model.Sheet.Assessment.RowVersion;
        return View(model);
    }

    [HttpPost]
    [ActionName("Import")]
    public async Task<IActionResult> Upload(MarkImportViewModel model, CancellationToken cancellationToken)
    {
        model.Sheet = await marks.GetSheetAsync(model.Key, cancellationToken);
        if (!ModelState.IsValid)
            return View(nameof(Import), model);
        using var content = new MemoryStream();
        await model.File!.CopyToAsync(content, cancellationToken);
        model.Result = await marks.ImportAsync(model.Key, model.RowVersion ?? "", new FileUpload(model.File.FileName, content.ToArray()), cancellationToken);
        if (model.Result.Problems.Count > 0)
            return View(nameof(Import), model);
        TempData.SetMessage($"The marks of {model.Result.Saved} students are saved. The students see them now.");
        return RedirectToAction(nameof(Course), new { model.OfferingId });
    }

    /// <param name="assessmentId">Null for a new test.</param>
    [HttpGet]
    public async Task<IActionResult> Test(int offeringId, int? assessmentId, CancellationToken cancellationToken)
    {
        var (course, test) = await FindAsync(offeringId, assessmentId, cancellationToken);
        var model = new TestViewModel { OfferingId = offeringId, AssessmentId = assessmentId, Course = course, Test = test };
        if (test is not null)
            (model.RowVersion, model.Kind, model.HeldOn, model.MaxMarks) = (test.RowVersion, test.Kind, test.HeldOn, test.MaxMarks);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Test(TestViewModel model, CancellationToken cancellationToken)
    {
        (model.Course, model.Test) = await FindAsync(model.OfferingId, model.AssessmentId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);
        await marks.SaveTestAsync(new SaveTestRequest(model.OfferingId, model.AssessmentId, model.RowVersion ?? "", model.Kind, model.HeldOn!.Value, model.MaxMarks!.Value), cancellationToken);
        TempData.SetMessage("The test is saved.");
        return RedirectToAction(nameof(Course), new { model.OfferingId });
    }

    [HttpGet]
    public async Task<IActionResult> TakeOut(int offeringId, int assessmentId, CancellationToken cancellationToken)
    {
        var (course, test) = await FindAsync(offeringId, assessmentId, cancellationToken);
        return View(new TakeOutTestViewModel { OfferingId = offeringId, AssessmentId = assessmentId, RowVersion = test!.RowVersion, Course = course, Test = test });
    }

    [HttpPost]
    public async Task<IActionResult> TakeOut(TakeOutTestViewModel model, CancellationToken cancellationToken)
    {
        (model.Course, model.Test) = await FindAsync(model.OfferingId, model.AssessmentId, cancellationToken);
        await marks.CancelTestAsync(model.OfferingId, model.AssessmentId, model.RowVersion ?? "", cancellationToken);
        TempData.SetMessage("The test is taken out.");
        return RedirectToAction(nameof(Course), new { model.OfferingId });
    }

    private async Task<(MarkingCourseDto Course, AssessmentDto? Test)> FindAsync(int offeringId, int? assessmentId, CancellationToken cancellationToken)
    {
        var course = await marks.GetCourseAsync(offeringId, cancellationToken);
        return (course, assessmentId is null ? null : course.Parts.SelectMany(p => p.Assessments).FirstOrDefault(a => a.Id == assessmentId)
            ?? throw new UA.Framework.Exceptions.NotFoundException("This test does not exist any more. Choose one from the course."));
    }
}

/// <summary>The own in-course marks of a student (FR-EXM-12, UR-10).</summary>
[Area("Examinations")]
[Authorize(Policy = Policies.OwnStudentPages)]
public class MyMarksController(IMyMarksService marks) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? termId, CancellationToken cancellationToken) => View(await marks.GetAsync(termId, cancellationToken));
}
