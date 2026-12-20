using UA.Entities.Administration;
using UA.Framework.Constants;

namespace UA.DataAccess.Data.Interceptors;

/// <summary>
/// The tables whose changes go to the audit log (FR-SEC-07). Each later schema key adds its own: marks and results,
/// attendance after the edit window, student status, batch and section, readmissions, holds, dues, payments, refunds
/// and waivers.
/// </summary>
internal static class AuditedTables
{
    private static readonly Dictionary<Type, AuditedTable> Tables = new()
    {
        [typeof(UserAccount)] = new(ModuleCodes.Administration)
        {
            WithoutValue =
            [
                nameof(UserAccount.UserName), nameof(UserAccount.DisplayName), nameof(UserAccount.Email),
                nameof(UserAccount.MobileNumber), nameof(UserAccount.PasswordHash)
            ],
            NotLogged =
            [
                nameof(UserAccount.PasswordChangedAt), nameof(UserAccount.FailedSignInCount), nameof(UserAccount.LockedUntil),
                nameof(UserAccount.LastSignInAt), nameof(UserAccount.SecurityStamp)
            ]
        },
        [typeof(Role)] = new(ModuleCodes.Administration),
        [typeof(UserRole)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged = [nameof(UserRole.UserAccountId), nameof(UserRole.RoleId), nameof(UserRole.DepartmentId)]
        },
        [typeof(Permission)] = new(ModuleCodes.Administration),
        [typeof(RolePermission)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged = [nameof(RolePermission.RoleId), nameof(RolePermission.PermissionId)]
        },
        [typeof(ActingAppointment)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged =
            [
                nameof(ActingAppointment.UserAccountId), nameof(ActingAppointment.RoleId), nameof(ActingAppointment.DepartmentId)
            ]
        },
        [typeof(ApprovalRecord)] = new(ModuleCodes.Administration) { AlwaysLogged = [nameof(ApprovalRecord.ReferenceNo)] },
        [typeof(ApprovalRecordDepartment)] = new(ModuleCodes.Administration),
        [typeof(ApprovalRecordRole)] = new(ModuleCodes.Administration),
        [typeof(Notice)] = new(ModuleCodes.Administration),
        [typeof(NoticeVersion)] = new(ModuleCodes.Administration)
        {
            // The text is long, and every version keeps its own (FR-WEB-07).
            WithoutValue = [nameof(NoticeVersion.Body)],
            AlwaysLogged = [nameof(NoticeVersion.NoticeId), nameof(NoticeVersion.VersionNo)]
        },
        [typeof(NotificationTemplate)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged = [nameof(NotificationTemplate.NotificationEventId), nameof(NotificationTemplate.Channel)]
        },
        [typeof(RestoreRun)] = new(ModuleCodes.Administration) { AlwaysLogged = [nameof(RestoreRun.BackupRunId), nameof(RestoreRun.Purpose)] },
        [typeof(ConfigurationParameter)] = new(ModuleCodes.Administration),
        [typeof(ConfigurationParameterValue)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged =
            [
                nameof(ConfigurationParameterValue.ConfigurationParameterId), nameof(ConfigurationParameterValue.DepartmentId)
            ]
        }
    };

    public static AuditedTable? Find(Type entityType) => Tables.GetValueOrDefault(entityType);
}

/// <param name="ModuleCode">Used when the action was not taken on the page of a module.</param>
internal sealed record AuditedTable(string ModuleCode)
{
    /// <summary>
    /// Logged as changed, but without the old and new value: an entry stays for ever, so it must not hold secrets or
    /// personal data that has to be anonymised later (NFR-PRV-02, NFR-PRV-03).
    /// </summary>
    public IReadOnlyCollection<string> WithoutValue { get; init; } = [];

    /// <summary>What the row is about. Logged with every change, also when the field itself stays the same.</summary>
    public IReadOnlyCollection<string> AlwaysLogged { get; init; } = [];

    /// <summary>Bookkeeping that is no sensitive change.</summary>
    public IReadOnlyCollection<string> NotLogged { get; init; } = [];
}
