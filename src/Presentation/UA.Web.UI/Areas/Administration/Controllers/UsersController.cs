using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>Accounts and their roles (FR-SEC-04).</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.UserView)]
public class UsersController(IUserAccountService users, IClock clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(UserListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await users.SearchAsync(
            new UserSearchRequest(model.Text, model.Role, model.Status, model.Page, SortOrder.From(model.Sort, model.Dir)), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) =>
        View(await users.GetAsync(id, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Permissions.UserManage)]
    public IActionResult Create() => View(new CreateUserViewModel { Role = new RoleFieldsViewModel { StartDate = clock.Today } });

    [HttpPost]
    [Authorize(Policy = Permissions.UserManage)]
    public async Task<IActionResult> Create(CreateUserViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var id = await users.CreateAsync(new CreateUserRequest(
            model.UserName, model.DisplayName, model.Email, model.MobileNumber, model.ExpiresOn, model.Role.ToRequest()), cancellationToken);
        TempData.SetMessage("The account is created. A link to set the password is on its way; it works for 30 minutes. After that the person uses \"Forgot your password?\"."
            + (string.IsNullOrWhiteSpace(model.Email) ? $" Tell the person the user name, {model.UserName.Trim()}: it is not sent by SMS." : ""));
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Permissions.UserManage)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var user = await users.GetAsync(id, cancellationToken);
        return View(new EditUserViewModel
        {
            Id = user.Id,
            Version = user.Version,
            DisplayName = user.DisplayName,
            Email = user.Email,
            MobileNumber = user.MobileNumber,
            ExpiresOn = user.ExpiresOn,
            IsStudent = user.IsStudent
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.UserManage)]
    public async Task<IActionResult> Edit(EditUserViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await users.UpdateAsync(new UpdateUserRequest(
            model.Id, model.Version, model.DisplayName, model.Email, model.MobileNumber, model.ExpiresOn,
            model.ApprovalReferenceNo, model.ApprovalReason), cancellationToken);
        return Done(model.Id, "The account is saved.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.UserManage)]
    public async Task<IActionResult> AddRole(int id, CancellationToken cancellationToken) => View(new AddRoleViewModel
    {
        Id = id,
        PersonName = (await users.GetAsync(id, cancellationToken)).DisplayName,
        Role = new RoleFieldsViewModel { StartDate = clock.Today }
    });

    [HttpPost]
    [Authorize(Policy = Permissions.UserManage)]
    public async Task<IActionResult> AddRole(AddRoleViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await users.AddRoleAsync(model.Id, model.Role.ToRequest()! with { OrderReferenceNo = model.OrderReferenceNo }, cancellationToken);
        return Done(model.Id, "The role is given. The person has to sign in again.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.UserManage)]
    public async Task<IActionResult> RevokeRole(int id, int roleId, CancellationToken cancellationToken)
    {
        var user = await users.GetAsync(id, cancellationToken);
        var role = user.Roles.SingleOrDefault(r => r.Id == roleId && r.CanBeRevoked)
            ?? throw new NotFoundException("This role has ended or does not exist. Open the account again.");
        return View(new ReasonViewModel
        {
            Id = id,
            RoleId = roleId,
            PersonName = user.DisplayName,
            RoleName = role.DepartmentName is null ? role.RoleName : $"{role.RoleName}, {role.DepartmentName}"
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.UserManage)]
    public async Task<IActionResult> RevokeRole(ReasonViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await users.RevokeRoleAsync(model.Id, model.RoleId ?? 0, model.Reason, cancellationToken);
        return Done(model.Id, "The role is revoked.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.UserManage)]
    public Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken) => ReasonFormAsync(id, cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.UserManage)]
    public async Task<IActionResult> Deactivate(ReasonViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await users.DeactivateAsync(model.Id, model.Reason, cancellationToken);
        return Done(model.Id, "The account is deactivated. Its open sessions have ended.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.UserManage)]
    public Task<IActionResult> Reactivate(int id, CancellationToken cancellationToken) => ReasonFormAsync(id, cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.UserManage)]
    public async Task<IActionResult> Reactivate(ReasonViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await users.ReactivateAsync(model.Id, model.Reason, cancellationToken);
        return Done(model.Id, "The account is active again.");
    }

    private async Task<IActionResult> ReasonFormAsync(int id, CancellationToken cancellationToken) =>
        View(new ReasonViewModel { Id = id, PersonName = (await users.GetAsync(id, cancellationToken)).DisplayName });

    private RedirectToActionResult Done(int id, string message)
    {
        TempData.SetMessage(message);
        return RedirectToAction(nameof(Details), new { id });
    }
}
