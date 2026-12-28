using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Administration;
using UA.Framework.Security;

namespace UA.Facade.Tests.Rules.Administration;

public class AccessRuleTests
{
    private const string NoticeEdit = Permissions.NoticeEdit;

    private static readonly MatrixGrant[] Matrix =
    [
        new(Roles.Registrar, RoleScopeType.University, NoticeEdit),
        new(Roles.DepartmentChairman, RoleScopeType.Department, NoticeEdit),
        new(Roles.WebsiteEditor, RoleScopeType.Assignment, NoticeEdit),
        new(Roles.Teacher, RoleScopeType.Assignment, Permissions.AuditView)
    ];

    private static IReadOnlyList<RoleAccess> Find(string permission, params HeldRole[] held) =>
        AccessRule.FindAccess(held, Matrix, permission);

    [Fact]
    public void SR04_Access_is_denied_without_a_row_in_the_matrix()
    {
        Assert.Empty(Find(NoticeEdit));
        Assert.Empty(Find(NoticeEdit, new HeldRole(Roles.Student)));
        Assert.Empty(Find(Permissions.UserManage, new HeldRole(Roles.Registrar)));
    }

    [Theory]
    [InlineData(Roles.Registrar, null, true, true)]
    [InlineData(Roles.DepartmentChairman, 2, true, false)]
    [InlineData(Roles.DepartmentChairman, 3, false, false)]
    [InlineData(Roles.WebsiteEditor, null, false, false)]
    public void FRSEC03_A_role_reaches_only_its_scope(string role, int? heldIn, bool coversDepartment2, bool coversUniversity)
    {
        var access = Assert.Single(Find(NoticeEdit, new HeldRole(role, heldIn)));

        Assert.Equal((coversDepartment2, coversUniversity), (access.Covers(2), access.CoversUniversity));
    }

    [Fact]
    public void NFRSEC06_Audit_log_stays_closed_even_when_the_matrix_allows_another_role() =>
        Assert.Empty(Find(Permissions.AuditView, new HeldRole(Roles.Teacher)));

    [Theory]
    [InlineData(Roles.SystemAdministrator, true)]
    [InlineData(Roles.Registrar, true)]
    [InlineData(Roles.ControllerOfExaminations, true)]
    [InlineData(Roles.Accountant, false)]
    [InlineData(Roles.ExamOfficeStaff, false)]
    public void NFRSEC06_Only_three_roles_may_hold_the_audit_permissions(string role, bool expected)
    {
        Assert.Equal(expected, PermissionMatrix.MayHold(role, Permissions.AuditView));
        Assert.Equal(expected, PermissionMatrix.MayHold(role, Permissions.AuditExport));
        Assert.True(PermissionMatrix.MayHold(role, Permissions.NoticeEdit));
    }

    [Fact]
    public void NFRPRV02_Only_the_Registrar_may_be_allowed_to_see_identity_numbers() =>
        Assert.Equal([Roles.Registrar], Roles.All.Where(role => PermissionMatrix.MayHold(role, Permissions.StudentIdentityNumberView)));

    [Theory]
    [InlineData(Permissions.UserManage)]
    [InlineData(Permissions.PermissionManage)]
    [InlineData(Permissions.ActingAppointmentManage)]
    [InlineData(Permissions.AppointingAuthorityManage)]
    public void FRSEC04_Only_the_System_Administrator_may_give_roles_and_permissions(string permission)
    {
        Assert.True(PermissionMatrix.MayHold(Roles.SystemAdministrator, permission));
        Assert.False(PermissionMatrix.MayHold(Roles.Registrar, permission));
        Assert.False(PermissionMatrix.MustHold(Roles.Registrar, permission));
        Assert.True(PermissionMatrix.MustHold(Roles.SystemAdministrator, permission));
    }

    [Theory]
    [InlineData(Permissions.UserView, true)]
    [InlineData(Permissions.BackupView, true)]
    [InlineData(Permissions.BackupRun, true)]
    [InlineData(Permissions.TemplateManage, false)]
    public void FRSEC03_What_recovers_the_system_is_never_taken_from_the_System_Administrator(string permission, bool expected) =>
        Assert.Equal(expected, PermissionMatrix.MustHold(Roles.SystemAdministrator, permission));

    [Fact]
    public void FRSEC05_The_appointment_is_named_only_when_no_own_role_allows_the_action()
    {
        var acting = new HeldRole(Roles.Registrar, null, 9);
        var own = new HeldRole(Roles.DepartmentChairman, 2);

        Assert.Equal(9, AccessRule.ActingAppointmentUsed(Find(NoticeEdit, acting)));
        Assert.Null(AccessRule.ActingAppointmentUsed(Find(NoticeEdit, acting, own)));
        Assert.Null(AccessRule.ActingAppointmentUsed([]));
    }
}
