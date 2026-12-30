using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Students;
using UA.Facade.Interface.Students;
using UA.Framework.Exceptions;
using UA.Web.UI.Areas.Students.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Students.Controllers;

/// <summary>
/// The own record of a student, linked from My account (FR-STU-16). It needs no permission: the Facade finds the record by the
/// signed-in person, never by an ID from the request (SR-04).
/// </summary>
[Area("Students")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class MyRecordController(IMyStudentRecordService records) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await GetAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Photo(CancellationToken cancellationToken)
    {
        var photo = await records.OpenPhotoAsync(cancellationToken);
        return File(photo.Content, photo.ContentType);
    }

    [HttpGet]
    public async Task<IActionResult> Addresses(CancellationToken cancellationToken)
    {
        var own = await GetAsync(cancellationToken);
        return View(new MyAddressesViewModel { RowVersion = own.RowVersion, PresentAddress = own.PresentAddress, PermanentAddress = own.PermanentAddress });
    }

    [HttpPost]
    public async Task<IActionResult> Addresses(MyAddressesViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.SaveAddressesAsync(new MyAddressesRequest(model.RowVersion, model.PresentAddress, model.PermanentAddress), cancellationToken);
        return Done("Your addresses are saved.");
    }

    [HttpGet]
    public async Task<IActionResult> MobileNumber(CancellationToken cancellationToken)
    {
        await GetAsync(cancellationToken);
        return View(new MyMobileNumberViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> MobileNumber(MyMobileNumberViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.ChangeMobileNumberAsync(new MyMobileNumberRequest(model.MobileNumber, model.Password), cancellationToken);
        return Done("Your mobile number is changed. A notice of it goes to your email address.");
    }

    [HttpGet]
    public async Task<IActionResult> ChangePhoto(CancellationToken cancellationToken) =>
        View(new MyPhotoViewModel { RowVersion = (await GetAsync(cancellationToken)).RowVersion });

    [HttpPost]
    public async Task<IActionResult> ChangePhoto(MyPhotoViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        using var content = new MemoryStream();
        await model.File!.CopyToAsync(content, cancellationToken);
        await records.SavePhotoAsync(model.RowVersion, new FileUpload(model.File.FileName, content.ToArray()), cancellationToken);
        return Done("Your photo is saved.");
    }

    private async Task<MyStudentRecordDto> GetAsync(CancellationToken cancellationToken) =>
        await records.GetAsync(cancellationToken) ?? throw new AccessDeniedException("Only a student has this page.");

    private RedirectToActionResult Done(string message)
    {
        TempData.SetMessage(message);
        return RedirectToAction(nameof(Index));
    }
}
