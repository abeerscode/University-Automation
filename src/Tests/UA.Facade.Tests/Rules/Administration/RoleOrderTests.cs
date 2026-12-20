using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Administration;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.Facade.Tests.Rules.Administration;

public class RoleOrderTests
{
    private static readonly DateTimeOffset Entered = new(2027, 1, 10, 9, 0, 0, TimeSpan.FromHours(6));
    private static readonly ApprovingBody Syndicate = new() { Code = ApprovingBodyCodes.Syndicate, Name = "Syndicate" };
    private static readonly ApprovingBody Registrar = new() { Code = ApprovingBodyCodes.Registrar, Name = "Registrar" };

    private static Role Privileged(string code, RoleScopeType scope = RoleScopeType.Office) =>
        new() { Code = code, Name = code, ScopeType = scope, NeedsAuthorization = true, CanBeActing = true };

    [Theory]
    [InlineData(Roles.Registrar, ApprovingBodyCodes.Syndicate, true)]
    [InlineData(Roles.Registrar, ApprovingBodyCodes.Registrar, false)] // nobody appoints their own office
    [InlineData(Roles.ControllerOfExaminations, ApprovingBodyCodes.Registrar, false)]
    [InlineData(Roles.Accountant, ApprovingBodyCodes.Registrar, true)]
    [InlineData(Roles.SystemAdministrator, ApprovingBodyCodes.Registrar, true)]
    [InlineData(Roles.SystemAdministrator, ApprovingBodyCodes.Syndicate, true)]
    public void Q10_Only_the_Syndicate_or_the_Registrar_orders_a_privileged_role(string role, string body, bool isAllowed) =>
        Assert.Equal(isAllowed, RoleOrder.FindLineProblem(
            ApprovalTypeCodes.RoleAssignment, body == ApprovingBodyCodes.Syndicate ? Syndicate : Registrar, Privileged(role), null) is null);

    [Fact]
    public void Q10_A_line_names_a_role_of_its_type_with_the_department_it_needs()
    {
        var teacher = new Role { Code = Roles.Teacher, Name = "Teacher", ScopeType = RoleScopeType.Department };
        var chairman = Privileged(Roles.DepartmentChairman, RoleScopeType.Department);

        Assert.Contains("given without an order", RoleOrder.FindLineProblem(ApprovalTypeCodes.RoleAssignment, Syndicate, teacher, 2), StringComparison.Ordinal);
        Assert.Contains("Nobody can be acting", RoleOrder.FindLineProblem(ApprovalTypeCodes.ActingAppointment, Syndicate, teacher, 2), StringComparison.Ordinal);
        Assert.Contains("Choose the department", RoleOrder.FindLineProblem(ApprovalTypeCodes.RoleAssignment, Syndicate, chairman, null), StringComparison.Ordinal);
        Assert.Contains("Leave the department", RoleOrder.FindLineProblem(ApprovalTypeCodes.RoleAssignment, Syndicate, Privileged(Roles.Registrar), 2), StringComparison.Ordinal);
        Assert.Null(RoleOrder.FindLineProblem(ApprovalTypeCodes.RoleAssignment, Syndicate, chairman, 2));
        Assert.Null(RoleOrder.FindLineProblem(ApprovalTypeCodes.ActingAppointment, Registrar, Privileged(Roles.Registrar), null)); // Q-12 is open
    }

    [Theory]
    [InlineData(ApprovalTypeCodes.RoleAssignment, 0, false)]
    [InlineData(ApprovalTypeCodes.ActingAppointment, 0, false)]
    [InlineData(ApprovalTypeCodes.RoleAssignment, 2, true)]
    [InlineData(ApprovalTypeCodes.ParameterChange, 0, true)]
    [InlineData(ApprovalTypeCodes.ParameterChange, 1, false)]
    public void Q10_An_order_names_persons_and_other_decisions_do_not(string type, int lines, bool isAllowed) =>
        Assert.Equal(isAllowed, RoleOrder.FindCountProblem(type, lines) is null);

    [Theory]
    [InlineData(5, 9, false, true)]
    [InlineData(null, 9, false, false)] // unknown recorder
    [InlineData(9, 9, false, false)] // the administrator recorded it
    [InlineData(9, 9, true, true)] // except for the first Registrar
    [InlineData(7, 9, false, false)] // recorded by a person who receives a role by it
    public void BR43_An_order_is_recorded_by_someone_else(int? recordedBy, int givenBy, bool isFirstRegistrar, bool isAllowed) =>
        Assert.Equal(isAllowed, RoleOrder.FindRecorderProblem(recordedBy, givenBy, [7, 8], isFirstRegistrar) is null);

    [Theory]
    [InlineData(null, 0, false)] // in use
    [InlineData(0, 0, true)] // revoked on the day it was entered
    [InlineData(1, 5, true)] // revoked before its first day
    [InlineData(5, 5, false)] // revoked on its first day, after the day of entry
    [InlineData(6, 5, false)] // held, then lost: a new order is needed
    public void Q10_A_line_gives_one_role_unless_an_entry_mistake_is_put_right(int? revokedAfterDays, int startsAfterDays, bool isFree)
    {
        UserRole use = new()
        {
            CreatedAt = Entered, StartDate = DateOnly.FromDateTime(Entered.DateTime).AddDays(startsAfterDays),
            RevokedAt = revokedAfterDays is { } days ? Entered.AddDays(days) : null
        };

        Assert.Equal(isFree, RoleOrder.IsFree([use]));
        Assert.True(RoleOrder.IsFree([]));
    }
}
