using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>Attendance and standing of the sections (FR-ACA-14, FR-ACA-17).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.AttendanceView)]
public class AttendanceController(IAttendanceService attendance) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(AttendanceViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await attendance.SearchAsync(model.ToRequest(), cancellationToken);
        ModelState.Remove(nameof(model.TermId));
        model.TermId = model.Result.Term?.Id;
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.AttendanceExport)]
    public async Task<IActionResult> Export([FromForm] AttendanceViewModel model, [FromForm] ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await attendance.ExportAsync(model.ToRequest(), format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}

/// <summary>The section of the signed-in mentor (FR-FAC-10).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.OwnSectionView)]
public class MySectionController(IAttendanceService attendance) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? sectionId, int? termId, int page = 1, CancellationToken cancellationToken = default) =>
        View(await attendance.GetMentoredAsync(sectionId, termId, page, cancellationToken));
}

/// <summary>The own attendance of a student (FR-ACA-14, UR-07).</summary>
[Area("Academics")]
[Authorize(Policy = Policies.OwnStudentPages)]
public class MyAttendanceController(IAttendanceService attendance) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? termId, CancellationToken cancellationToken) => View(await attendance.GetMineAsync(termId, cancellationToken));
}
