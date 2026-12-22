using UA.Facade.DTO.Administration;

namespace UA.Facade.DTO.Common;

/// <summary>
/// One dashboard for everybody (UI-22, UI-23): the part of each role the user holds, then the latest notices (UI-26). A part is
/// null when the user does not hold its role. The parts of the other roles come with their modules (UI-27 to UI-35, FR-SEC-11).
/// </summary>
public sealed record DashboardDto(AdministratorDashboardDto? Administrator, IReadOnlyList<PublishedNoticeDto> LatestNotices);

/// <summary>
/// UI-34. Each value is null when no role of the user allows the page it comes from, and the box is then left out.
/// </summary>
/// <param name="ActiveUsers">Accounts that can be used today.</param>
/// <param name="LockedAccounts">Accounts locked now after failed sign-ins (FR-SEC-01).</param>
/// <param name="FailedMessages">Emails and SMS that could not be delivered in the last <see cref="DashboardDefaults.FailedMessageDays"/> days.</param>
/// <param name="Backup">The last full backup, or whether backups are set up at all (FR-SEC-13).</param>
/// <param name="LatestAudit">The latest changes in the administration of the system (FR-SEC-07).</param>
public sealed record AdministratorDashboardDto(
    int? ActiveUsers, int? LockedAccounts, int? FailedMessages, BackupSummaryDto? Backup, IReadOnlyList<AuditListItemDto>? LatestAudit);

public sealed record BackupSummaryDto(bool IsSetUp, DateTimeOffset? LastFull);

public static class DashboardDefaults
{
    /// <summary>The number of notices and audit entries a dashboard shows; the full lists have their own pages.</summary>
    public const int LatestCount = 5;

    public const int FailedMessageDays = 7;
}
