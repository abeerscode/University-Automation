using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Models;
using PermissionCodes = UA.Framework.Security.Permissions;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>The permission matrix, one role at a time so that it fits a phone (FR-SEC-03).</summary>
[Area("Administration")]
[Authorize(Policy = PermissionCodes.PermissionManage)]
public class PermissionsController(IPermissionMatrixService matrix) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await matrix.GetRolesAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var role = await matrix.GetRoleAsync(id, cancellationToken);
        return View(new EditPermissionsViewModel
        {
            RoleCode = role.RoleCode,
            RoleName = role.RoleName,
            IsOwnRole = role.IsOwnRole,
            Permissions = [.. role.Permissions.Select(p => new PermissionRowViewModel
            {
                Code = p.Code,
                Name = p.Name,
                IsExport = p.IsExport,
                IsFixed = p.IsFixed,
                WasAllowed = p.IsAllowed,
                IsAllowed = p.IsAllowed
            })]
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditPermissionsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await matrix.SaveRoleAsync(new SaveRolePermissionsRequest(model.RoleCode, model.Reason,
            [.. model.Permissions.Select(p => new PermissionChangeDto(p.Code, p.WasAllowed, p.IsAllowed))]), cancellationToken);
        TempData.SetMessage("The permissions are saved. They apply from the next page each user opens.");
        return RedirectToAction(nameof(Edit), new { id = model.RoleCode });
    }
}
