using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Academics;
using UA.Framework.Common;
using UA.Framework.Security;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The courses of the signed-in teacher (FR-FAC-07).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.OwnOfferingView)]
public class MyOfferingsController(IClassListService lists) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? termId, CancellationToken cancellationToken) => View(await lists.GetMineAsync(termId, cancellationToken));
}

/// <summary>The students of a course, for its teachers and for the department (FR-ACA-17, FR-FAC-07).</summary>
[Area("Academics")]
[Authorize(Policy = Policies.ClassLists)]
public class ClassListsController(IClassListService lists) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Details(int id, int page = 1, CancellationToken cancellationToken = default) => View(await lists.GetAsync(id, page, cancellationToken));

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Photo(int id, string studentId, CancellationToken cancellationToken)
    {
        var photo = await lists.OpenPhotoAsync(id, studentId, cancellationToken);
        return File(photo.Content, photo.ContentType);
    }

    [HttpPost]
    public async Task<IActionResult> Export([FromForm] int offeringId, [FromForm] ExportFormat format, CancellationToken cancellationToken)
    {
        var file = await lists.ExportAsync(offeringId, format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
