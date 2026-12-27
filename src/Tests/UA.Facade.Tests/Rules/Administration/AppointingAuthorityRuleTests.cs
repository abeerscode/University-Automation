using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Administration;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.Facade.Tests.Rules.Administration;

public class AppointingAuthorityRuleTests
{
    private static readonly Role Registrar = Privileged(13, Roles.Registrar, "Registrar");
    private static readonly Role Accountant = Privileged(15, Roles.Accountant, "Accountant");
    private static readonly Role Chairman = Privileged(5, Roles.DepartmentChairman, "Department Chairman", RoleScopeType.Department);
    private static readonly Role Administrator = Privileged(18, Roles.SystemAdministrator, "System Administrator", canBeActing: false);
    private static readonly Role Teacher = new() { Id = 3, Code = Roles.Teacher, Name = "Teacher" };

    private static readonly ApprovingBody Syndicate = new() { Code = ApprovingBodyCodes.Syndicate, Name = "Syndicate" };
    private static readonly ApprovingBody RegistrarOffice = new() { Code = ApprovingBodyCodes.Registrar, Name = "Registrar", OfficeRoleId = 13, OfficeRole = Registrar };
    private static readonly ApprovingBody Committee = new() { Code = "ACOM", Name = "Academic Committee", IsDepartmental = true };

    private static Role Privileged(int id, string code, string name, RoleScopeType scope = RoleScopeType.University, bool canBeActing = true) =>
        new() { Id = id, Code = code, Name = name, ScopeType = scope, CanBeActing = canBeActing, NeedsAuthorization = true };

    [Fact]
    public void Q23_An_order_of_the_type_ACT_is_acting_and_one_of_the_type_ROLE_permanent()
    {
        Assert.Equal(AppointmentKind.Acting, AppointingAuthorityRule.KindOf(ApprovalTypeCodes.ActingAppointment));
        Assert.Equal(AppointmentKind.Permanent, AppointingAuthorityRule.KindOf(ApprovalTypeCodes.RoleAssignment));
    }

    [Fact]
    public void Q12_Only_a_body_on_the_list_orders_and_the_refusal_names_those_that_may()
    {
        Assert.Null(AppointingAuthorityRule.FindBodyProblem(AppointmentKind.Acting, RegistrarOffice, Accountant, [Syndicate, RegistrarOffice]));
        Assert.Equal("The Academic Committee may not order the appointment of acting Accountant. Only the Registrar or the Syndicate may.",
            AppointingAuthorityRule.FindBodyProblem(AppointmentKind.Acting, Committee, Accountant, [Syndicate, RegistrarOffice]));
        Assert.Contains("At the moment no body may",
            AppointingAuthorityRule.FindBodyProblem(AppointmentKind.Permanent, Syndicate, Accountant, []), StringComparison.Ordinal);
    }

    [Fact]
    public void Q19_No_office_orders_its_own_holder()
    {
        foreach (var kind in Enum.GetValues<AppointmentKind>())
        {
            Assert.Contains("No office orders its own holder", AppointingAuthorityRule.FindEntryProblem(kind, Registrar, RegistrarOffice), StringComparison.Ordinal);
            Assert.Null(AppointingAuthorityRule.FindEntryProblem(kind, Accountant, RegistrarOffice));
            Assert.Null(AppointingAuthorityRule.FindEntryProblem(kind, Registrar, Syndicate));
        }
    }

    [Fact]
    public void Q23_An_entry_is_for_a_role_that_needs_an_order_of_its_kind()
    {
        Assert.Contains("Nobody can be acting", AppointingAuthorityRule.FindEntryProblem(AppointmentKind.Acting, Teacher, Syndicate), StringComparison.Ordinal);
        Assert.Contains("without an order", AppointingAuthorityRule.FindEntryProblem(AppointmentKind.Permanent, Teacher, Syndicate), StringComparison.Ordinal);
        Assert.Contains("only for its own department", AppointingAuthorityRule.FindEntryProblem(AppointmentKind.Acting, Accountant, Committee), StringComparison.Ordinal);
        Assert.Null(AppointingAuthorityRule.FindEntryProblem(AppointmentKind.Acting, Chairman, Committee));
    }

    [Fact]
    public void Q21_The_entries_for_the_administrator_are_not_changed_in_the_list()
    {
        Assert.Contains("cannot be changed here", AppointingAuthorityRule.FindEntryProblem(AppointmentKind.Permanent, Administrator, Syndicate), StringComparison.Ordinal);
        Assert.Contains("cannot be changed here", AppointingAuthorityRule.FindFixedRoleProblem(Administrator), StringComparison.Ordinal);
        Assert.Null(AppointingAuthorityRule.FindFixedRoleProblem(Accountant));
    }

    [Fact]
    public void BR43_Nobody_who_may_gain_takes_part_in_a_change()
    {
        string[] administrator = [Roles.SystemAdministrator];

        Assert.Null(AppointingAuthorityRule.FindInterestProblem(administrator, Accountant, Registrar));
        Assert.Null(AppointingAuthorityRule.FindInterestProblem([Roles.Registrar], Accountant, officeRole: null));
        Assert.Contains("the role Accountant", // the role the entry is for
            AppointingAuthorityRule.FindInterestProblem([.. administrator, Roles.Accountant], Accountant, Registrar), StringComparison.Ordinal);
        Assert.Contains("the role Registrar", // the office that gets or loses the power
            AppointingAuthorityRule.FindInterestProblem([.. administrator, Roles.Registrar], Accountant, Registrar), StringComparison.Ordinal);
        Assert.Contains("person who entered this change",
            AppointingAuthorityRule.FindInterestProblem([Roles.Registrar], Accountant, Registrar, isRequester: true), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(5, null, true)] // the change is entered
    [InlineData(5, 9, true)]
    [InlineData(9, 9, false)] // the second person recorded the paper
    [InlineData(null, null, false)] // unknown recorder
    [InlineData(null, 9, false)]
    public void BR43_The_one_who_decides_did_not_record_the_decision(int? recordedBy, int? deciderId, bool isAllowed) =>
        Assert.Equal(isAllowed, AppointingAuthorityRule.FindRecorderProblem(recordedBy, deciderId) is null);

    [Fact]
    public void Q12_The_last_body_for_an_office_stays()
    {
        Assert.Contains("last body", AppointingAuthorityRule.FindLastEntryProblem(AppointmentKind.Acting, Registrar, 0), StringComparison.Ordinal);
        Assert.Null(AppointingAuthorityRule.FindLastEntryProblem(AppointmentKind.Acting, Registrar, 1));
    }
}
