using UA.Framework.Security;

namespace UA.Facade.Rules.Administration;

/// <summary>The cells of the permission matrix that the specification fixes; all others are free (FR-SEC-03).</summary>
public static class PermissionMatrix
{
    /// <summary>NFR-SEC-06: the audit log is readable only by these roles.</summary>
    private static readonly string[] AuditReaders =
        [Roles.SystemAdministrator, Roles.Registrar, Roles.ControllerOfExaminations];

    /// <summary>
    /// FR-SEC-04, FR-SEC-05: the System Administrator does this. Anyone else could give themselves any role (Q-10),
    /// or decide who may order one (Q-21).
    /// </summary>
    private static readonly string[] OnlyTheAdministrator =
        [
            Permissions.UserManage, Permissions.PermissionManage, Permissions.ActingAppointmentManage,
            Permissions.AppointingAuthorityManage
        ];

    public static bool MayHold(string role, string permission) =>
        permission is Permissions.AuditView or Permissions.AuditExport ? AuditReaders.Contains(role)
        : permission == Permissions.StudentIdentityNumberView ? role == Roles.Registrar // NFR-PRV-02
        : role == Roles.SystemAdministrator || !OnlyTheAdministrator.Contains(permission);

    /// <summary>
    /// Q-15: these are never taken away from the System Administrator. No other role may hold those of <see cref="OnlyTheAdministrator"/>, and without the
    /// others the accounts could not be seen or the system could not be recovered.
    /// </summary>
    public static bool MustHold(string role, string permission) => role == Roles.SystemAdministrator
        && (OnlyTheAdministrator.Contains(permission)
            || permission is Permissions.UserView or Permissions.BackupView or Permissions.BackupRun);
}
