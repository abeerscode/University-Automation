using UA.Facade.Rules.Common;

namespace UA.Facade.Tests.Rules.Common;

public class SeparationOfDutiesTests
{
    [Theory]
    [InlineData(7, 7, false)]
    [InlineData(7, 8, true)]
    [InlineData(7, null, true)] // the system made the entry
    public void BR43_Nobody_approves_their_own_entry(int approver, int? enteredBy, bool isAllowed) =>
        Assert.Equal(isAllowed, SeparationOfDuties.FindApprovalProblem(approver, enteredBy) is null);

    [Theory]
    [InlineData(7, 7, false)]
    [InlineData(7, 8, true)]
    [InlineData(null, 8, true)] // the start-up of a new installation
    public void BR43_Nobody_extends_their_own_access(int? user, int account, bool isAllowed) =>
        Assert.Equal(isAllowed, SeparationOfDuties.FindOwnAccessProblem(user, account) is null);
}
