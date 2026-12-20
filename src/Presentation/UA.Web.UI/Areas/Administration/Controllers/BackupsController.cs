using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Web.UI.Areas.Administration.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Administration.Controllers;

/// <summary>The state of the backups, and the tools for backups and restores (FR-SEC-13).</summary>
[Area("Administration")]
[Authorize(Policy = Permissions.BackupView)]
public class BackupsController(IBackupService backups, IClock clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken, int page = 1)
    {
        var model = new BackupsViewModel(await backups.GetStatusAsync(cancellationToken), await backups.ListAsync(page, cancellationToken));
        if (model.Status.Jobs.Any(job => job.Status is "Queued" or "Running"))
            Response.Headers["Refresh"] = "5"; // SR-15: the progress is never older than 5 seconds
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.BackupRun)]
    public async Task<IActionResult> BackUp(CancellationToken cancellationToken)
    {
        await backups.RequestBackupAsync(cancellationToken);
        TempData.SetMessage("The backup starts within half a minute.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.BackupRun)]
    public async Task<IActionResult> TestRestore(CancellationToken cancellationToken)
    {
        await backups.RequestRestoreTestAsync(cancellationToken);
        TempData.SetMessage("The restore test starts within half a minute. It works on a copy; the real data is not touched.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Policy = Permissions.BackupRun)]
    public async Task<IActionResult> RecordRecovery(CancellationToken cancellationToken) =>
        View(new RecordRecoveryViewModel { Backups = await backups.ListFullBackupsAsync(cancellationToken) });

    [HttpPost]
    [Authorize(Policy = Permissions.BackupRun)]
    public async Task<IActionResult> RecordRecovery(RecordRecoveryViewModel model, CancellationToken cancellationToken)
    {
        model.Backups = await backups.ListFullBackupsAsync(cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await backups.RecordRecoveryAsync(new RecoveryRecord(
            model.BackupRunId!.Value, Local(model.StartedAt), Local(model.FinishedAt), Local(model.RestoredTo), model.Notes), cancellationToken);
        TempData.SetMessage("The recovery is recorded.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>The form holds local time, as every page shows it (Q-04).</summary>
    private DateTimeOffset Local(DateTime? time) => new(time!.Value, clock.Now.Offset);
}
