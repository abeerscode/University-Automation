using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Faculty;

namespace UA.Web.UI.Areas.Faculty.Controllers;

/// <summary>
/// The own profile of a faculty or staff member, linked from My account. It needs no permission: the Facade finds the profile
/// by the signed-in person, never by an ID from the request (SR-04).
/// </summary>
[Area("Faculty")]
[Authorize]
public class MyProfileController(IEmployeeService employees) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await employees.GetOwnAsync(cancellationToken));

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Photo(CancellationToken cancellationToken)
    {
        if (await employees.GetOwnAsync(cancellationToken) is not { HasPhoto: true } own)
            return NotFound();
        var photo = await employees.OpenPhotoAsync(own.Id, cancellationToken);
        return File(photo.Content, photo.ContentType);
    }
}
