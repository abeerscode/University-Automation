using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>Acting appointments (FR-SEC-05).</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.ActingAppointmentManage)]
public class ActingAppointmentsController(IActingAppointmentService appointments, IClock clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page, CancellationToken cancellationToken) =>
        View(await appointments.ListAsync(page, cancellationToken));

    [HttpGet]
    public IActionResult Create(string? userName) =>
        View(new ActingAppointmentViewModel { UserName = userName ?? "", StartDate = clock.Today });

    [HttpPost]
    public async Task<IActionResult> Create(ActingAppointmentViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await appointments.RecordAsync(new NewActingAppointment(model.UserName, model.RoleCode, model.DepartmentId,
            model.StartDate!.Value, model.EndDate!.Value, model.ReferenceNo), cancellationToken);
        TempData.SetMessage("The appointment is recorded. The person has to sign in again, with their own account. The role ends by itself after the last day.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Revoke(int id, CancellationToken cancellationToken)
    {
        var appointment = await appointments.GetAsync(id, cancellationToken);
        return View(new ReasonViewModel
        {
            Id = id,
            PersonName = appointment.PersonName,
            RoleName = appointment.DepartmentName is null ? appointment.RoleName : $"{appointment.RoleName}, {appointment.DepartmentName}"
        });
    }

    [HttpPost]
    public async Task<IActionResult> Revoke(ReasonViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await appointments.RevokeAsync(model.Id, model.Reason, cancellationToken);
        TempData.SetMessage("The appointment is revoked.");
        return RedirectToAction(nameof(Index));
    }
}
