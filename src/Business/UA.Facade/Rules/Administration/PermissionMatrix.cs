using UA.Framework.Security;

namespace UA.Facade.Rules.Administration;

/// <summary>The cells of the permission matrix that the specification fixes; all others are free (FR-SEC-03).</summary>
public static class PermissionMatrix
{
    /// <summary>NFR-SEC-06: the audit log is readable only by these roles.</summary>
    private static readonly string[] AuditReaders =
        [Roles.SystemAdministrator, Roles.Registrar, Roles.ControllerOfExaminations];

    /// <summary>
    /// FR-SEC-04, FR-SEC-05: the System Administrator does this. Anyone else could give themselves any role (Q-10).
    /// </summary>
    private static readonly string[] OnlyTheAdministrator =
        [Permissions.UserManage, Permissions.PermissionManage, Permissions.ActingAppointmentManage];

    public static bool MayHold(string role, string permission) =>
        permission is Permissions.AuditView or Permissions.AuditExport ? AuditReaders.Contains(role)
        : role == Roles.SystemAdministrator || !OnlyTheAdministrator.Contains(permission);

    /// <summary>Without these the matrix and the accounts could never be repaired.</summary>
    public static bool MustHold(string role, string permission) => role == Roles.SystemAdministrator
        && permission is (Permissions.PermissionManage or Permissions.UserView or Permissions.UserManage);
}
