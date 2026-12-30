using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Examinations;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Areas.Examinations.Controllers;

/// <summary>What the user sets, examines or tabulates, and the committees the user sits in (FR-EXM-03, FR-FAC-06). Each person sees only the own duties.</summary>
[Area("Examinations")]
[Authorize(Policy = Policies.OwnExamDuties)]
public class MyDutiesController(IExamDutyService duties) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await duties.GetMineAsync(cancellationToken));
}
