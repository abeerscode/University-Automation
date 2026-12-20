using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Framework.Security;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>The texts of the notifications per channel (FR-SEC-15).</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.TemplateManage)]
public class TemplatesController(ITemplateService templates) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await templates.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var template = await templates.GetAsync(id, cancellationToken);
        return View(Describe(new EditTemplateViewModel
        {
            Id = id, RowVersion = template.RowVersion, Subject = template.Subject, Body = template.Body, IsEnabled = template.IsEnabled
        }, template));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditTemplateViewModel model, CancellationToken cancellationToken)
    {
        Describe(model, await templates.GetAsync(model.Id, cancellationToken));
        if (!ModelState.IsValid)
            return View(model);

        await templates.SaveAsync(new SaveTemplateRequest(model.Id, model.RowVersion, model.Subject, model.Body, model.IsEnabled), cancellationToken);
        TempData.SetMessage("The template is saved. New messages use it.");
        return RedirectToAction(nameof(Index));
    }

    private static EditTemplateViewModel Describe(EditTemplateViewModel model, TemplateDto template)
    {
        model.EventName = template.EventName;
        model.Channel = template.Channel;
        model.Placeholders = template.Placeholders;
        return model;
    }
}
