using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Framework.Security;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>Which body may order which appointment (Q-12, Q-19 to Q-23). Reading and changing have their own permissions.</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.UserView)]
public class AppointingAuthoritiesController(IAppointingAuthorityService authorities) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page, CancellationToken cancellationToken) =>
        View(await authorities.ListAsync(page, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) =>
        View(await authorities.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.AppointingAuthorityManage)]
    public IActionResult Create() => View(new NewAuthorityViewModel());

    [HttpPost]
    [Authorize(Policy = Permissions.AppointingAuthorityManage)]
    public async Task<IActionResult> Create(NewAuthorityViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var id = await authorities.ProposeAsync(
            new NewAppointingAuthority(model.Kind, model.RoleCode, model.BodyCode, model.ReferenceNo, model.Reason), cancellationToken);
        TempData.SetMessage("The entry is proposed. It counts only after another System Administrator confirms it.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.AppointingAuthorityManage)]
    public async Task<IActionResult> End(int id, CancellationToken cancellationToken)
    {
        var entry = (await authorities.GetAsync(id, cancellationToken)).Entry;
        return entry.MayEnd
            ? View(new EndAuthorityViewModel { Id = id, Appointment = Appointment(entry), BodyName = entry.BodyName })
            : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.AppointingAuthorityManage)]
    public async Task<IActionResult> End(EndAuthorityViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await authorities.ProposeEndAsync(model.Id, model.ReferenceNo, model.Reason, cancellationToken);
        TempData.SetMessage("The end is proposed. The entry stays in force until another System Administrator confirms its end.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.AppointingAuthorityManage)]
    public async Task<IActionResult> Decide(int id, CancellationToken cancellationToken)
    {
        var details = await authorities.GetAsync(id, cancellationToken);
        if (!details.MayDecide)
            return RedirectToAction(nameof(Details), new { id });

        var change = Pending(details);
        return View(new DecideAuthorityViewModel
        {
            Id = id,
            ChangeId = change.Id,
            Effect = Effect(details.Entry),
            RequestedBy = change.RequestedBy,
            RequestReason = change.Reason,
            ApprovalRecordId = change.ApprovalRecordId,
            ReferenceNo = change.ReferenceNo,
            DecisionSubject = change.DecisionSubject
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.AppointingAuthorityManage)]
    public async Task<IActionResult> Decide(DecideAuthorityViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await authorities.DecideAsync(model.ChangeId, model.Confirm, model.Note, cancellationToken);
        TempData.SetMessage(model.Confirm
            ? "The change is confirmed. It counts for every new appointment from now on; earlier appointments stay as they are."
            : "The change is rejected. The list stays as it was.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.AppointingAuthorityManage)]
    public async Task<IActionResult> Withdraw(int id, CancellationToken cancellationToken)
    {
        var details = await authorities.GetAsync(id, cancellationToken);
        return details.MayWithdraw
            ? View(new WithdrawAuthorityViewModel { Id = id, ChangeId = Pending(details).Id, Effect = Effect(details.Entry) })
            : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.AppointingAuthorityManage)]
    public async Task<IActionResult> Withdraw(WithdrawAuthorityViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await authorities.WithdrawAsync(model.ChangeId, model.Reason, cancellationToken);
        TempData.SetMessage("The change is withdrawn. The list stays as it was.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    private static AuthorityChangeDto Pending(AppointingAuthorityDetailsDto details) => details.Changes.Single(c => c.Status == "Pending");

    private static string Appointment(AppointingAuthorityDto entry) => entry.Kind == "Acting" ? $"acting {entry.RoleName}" : entry.RoleName;

    private static string Effect(AppointingAuthorityDto entry) => entry.Waiting == "End"
        ? $"The {entry.BodyName} may no longer order the appointment of {Appointment(entry)}."
        : $"The {entry.BodyName} may order the appointment of {Appointment(entry)}.";
}
