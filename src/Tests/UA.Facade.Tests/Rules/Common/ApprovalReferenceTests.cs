using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Common;

namespace UA.Facade.Tests.Rules.Common;

public class ApprovalReferenceTests
{
    [Theory]
    [InlineData("CSE-ACT-2027-0001", "CSE", "ACT")]
    [InlineData("REG-ACT-2026-9999", "REG", "ACT")]
    public void BR41_A_number_in_the_format_is_accepted(string referenceNo, string dept, string type) =>
        Assert.Null(ApprovalReference.FindProblem(referenceNo, dept, type));

    [Theory]
    [InlineData("")]
    [InlineData("REG-ACT-2027-001")]
    [InlineData("REG-ACT-2027-00001")]
    [InlineData("REG-ACT-27-0001")]
    [InlineData("REG-2027-0001")]
    [InlineData("-ACT-2027-0001")]
    [InlineData("REG/ACT/2027/0001")]
    [InlineData("REG-ACT-২০২৭-0001")]
    [InlineData("REG-ACT-2027-0001 x")]
    [InlineData("REG-ACT-2027-0001\n")]
    public void BR41_Another_format_is_refused(string referenceNo) =>
        Assert.Contains("DEPT-TYPE-YYYY-NNNN", ApprovalReference.FindProblem(referenceNo, "REG", "ACT"), StringComparison.Ordinal);

    [Fact]
    public void BR41_The_parts_agree_with_the_department_and_the_type()
    {
        Assert.Contains("starts with CSE", ApprovalReference.FindProblem("CSE-ACT-2027-0001", "BBA", "ACT"), StringComparison.Ordinal);
        Assert.Contains("type ACT", ApprovalReference.FindProblem("CSE-ACT-2027-0001", "CSE", "FEE"), StringComparison.Ordinal);
    }

    [Fact]
    public void BR41_Only_a_departmental_body_has_a_department_and_the_decision_is_taken_already()
    {
        var today = new DateOnly(2027, 1, 10);
        var registrar = new ApprovingBody { Name = "Registrar" };
        var committee = new ApprovingBody { Name = "Academic Committee", IsDepartmental = true };

        Assert.Null(ApprovalReference.FindProblem(registrar, null, today, today));
        Assert.Null(ApprovalReference.FindProblem(committee, 2, today.AddYears(-9), today));
        Assert.Contains("Leave the department empty", ApprovalReference.FindProblem(registrar, 2, today, today), StringComparison.Ordinal);
        Assert.Contains("Choose the department", ApprovalReference.FindProblem(committee, null, today, today), StringComparison.Ordinal);
        Assert.Contains("in the future", ApprovalReference.FindProblem(registrar, null, today.AddDays(1), today), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, 2, 2, true)] // before SEC1a: only its department
    [InlineData(null, 2, 3, false)]
    [InlineData(null, 2, null, false)] // a department does not decide for the university
    [InlineData(null, null, 3, false)] // before SEC1a, no department: authorises nothing new
    [InlineData(ApprovalScope.OwnDepartment, 2, 2, true)]
    [InlineData(ApprovalScope.OwnDepartment, 2, 3, false)]
    [InlineData(ApprovalScope.University, null, 3, true)]
    [InlineData(ApprovalScope.University, null, null, true)]
    [InlineData(ApprovalScope.SelectedDepartments, null, 2, true)]
    [InlineData(ApprovalScope.SelectedDepartments, null, 3, false)]
    [InlineData(ApprovalScope.SelectedDepartments, null, null, false)] // never for the whole university
    public void Q11_A_decision_authorises_only_what_its_scope_covers(ApprovalScope? scope, int? record, int? action, bool isAllowed) =>
        Assert.Equal(isAllowed, ApprovalReference.FindCoverProblem(scope, record, [2], action, "Computer Science") is null);

    [Fact]
    public void Q11_A_university_body_chooses_its_scope_and_a_department_body_names_no_other_department()
    {
        var syndicate = new ApprovingBody { Name = "Syndicate" };
        var committee = new ApprovingBody { Name = "Academic Committee", IsDepartmental = true };

        Assert.Null(ApprovalReference.FindScopeProblem(syndicate, ApprovalScope.University, []));
        Assert.Null(ApprovalReference.FindScopeProblem(syndicate, ApprovalScope.SelectedDepartments, [2, 3]));
        Assert.Null(ApprovalReference.FindScopeProblem(committee, ApprovalScope.OwnDepartment, []));
        Assert.Contains("Choose for whom", ApprovalReference.FindScopeProblem(syndicate, null, []), StringComparison.Ordinal);
        Assert.Contains("at least one department", ApprovalReference.FindScopeProblem(syndicate, ApprovalScope.SelectedDepartments, []), StringComparison.Ordinal);
        Assert.Contains("names no departments", ApprovalReference.FindScopeProblem(syndicate, ApprovalScope.University, [2]), StringComparison.Ordinal);
        Assert.Contains("only for its own department", ApprovalReference.FindScopeProblem(committee, ApprovalScope.OwnDepartment, [3]), StringComparison.Ordinal);
    }

    [Fact]
    public void BR41_Spaces_around_and_small_letters_do_not_make_another_number() =>
        Assert.Equal("REG-ACT-2027-0001", ApprovalReference.Normalize(" reg-act-2027-0001 "));
}
