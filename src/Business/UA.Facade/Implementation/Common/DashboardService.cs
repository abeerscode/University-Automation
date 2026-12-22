using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Framework.Constants;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Common;

/// <summary>
/// UI-26, UI-34. Each box reads only what the user may open on its own page (SR-04): the part of a role needs that role, and each
/// box also that this role allows the page it comes from, as widely as the page asks.
/// </summary>
internal sealed class DashboardService(
    ICurrentUser currentUser, IAccessService access, IRepository<UserAccount> accounts, IRepository<NotificationDelivery> deliveries,
    IBackupService backups, IAuditLogService auditLog, INoticeBoardService noticeBoard, IClock clock) : IDashboardService
{
    public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var administrator = currentUser.IsInRole(Roles.SystemAdministrator) ? await GetAdministratorAsync(cancellationToken) : null;
        var notices = await noticeBoard.ListAsync(1, cancellationToken);
        return new DashboardDto(administrator, [.. notices.Items.Take(DashboardDefaults.LatestCount)]);
    }

    private async Task<AdministratorDashboardDto> GetAdministratorAsync(CancellationToken cancellationToken)
    {
        var now = clock.Now;
        var today = clock.Today;
        int? activeUsers = null, lockedAccounts = null, failedMessages = null;
        if (await IsAllowedAsync(Permissions.UserView, cancellationToken))
        {
            // The same test as AccountStanding.IsUsable, written so that the database counts.
            activeUsers = await accounts.Query().CountAsync(
                a => a.Status == UserAccountStatus.Active && !(a.ExpiresOn < today), cancellationToken);
            lockedAccounts = await accounts.Query().CountAsync(a => a.LockedUntil > now, cancellationToken);
        }

        if (await IsAllowedAsync(Permissions.JobView, cancellationToken))
        {
            var since = now.AddDays(-DashboardDefaults.FailedMessageDays);
            failedMessages = await deliveries.Query().CountAsync(
                d => d.Status == DeliveryStatus.Failed && d.CreatedAt >= since, cancellationToken);
        }

        BackupSummaryDto? backup = null;
        if (await IsAllowedAsync(Permissions.BackupView, cancellationToken))
        {
            var status = await backups.GetStatusAsync(cancellationToken);
            backup = new BackupSummaryDto(status.IsSetUp, status.LastFull);
        }

        IReadOnlyList<AuditListItemDto>? latestAudit = null;
        if (await IsAllowedAsync(Permissions.AuditView, cancellationToken))
        {
            // "Important" (UI-34): what was changed or exported in the administration of the system, not what was only read.
            var page = await auditLog.SearchAsync(
                new AuditSearchRequest(null, null, ModuleCodes.Administration, null, null, null, 1, ChangesOnly: true), cancellationToken);
            latestAudit = [.. page.Items.Take(DashboardDefaults.LatestCount)];
        }

        return new AdministratorDashboardDto(activeUsers, lockedAccounts, failedMessages, backup, latestAudit);
    }

    /// <summary>
    /// The pages behind these boxes need the whole university (they call RequireForAsync with no department), and the boxes are
    /// the System Administrator's: so that role itself must allow the page university-wide (SR-04). Nothing is refused here.
    /// </summary>
    private async Task<bool> IsAllowedAsync(string permission, CancellationToken cancellationToken) =>
        (await access.FindScopeAsync(permission, Roles.SystemAdministrator, cancellationToken)).IsUniversityWide;
}
