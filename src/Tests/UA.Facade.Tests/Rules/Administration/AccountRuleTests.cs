using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Administration;

namespace UA.Facade.Tests.Rules.Administration;

public class AccountRuleTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 9, 0, 0, TimeSpan.FromHours(6));
    private static readonly DateOnly Today = new(2027, 1, 10);

    [Fact]
    public void FRSEC01_Fourth_failure_only_counts() =>
        Assert.Equal((4, null), SignInLockout.RegisterFailure(3, limit: 5, lockMinutes: 15, Now));

    [Fact]
    public void FRSEC01_Fifth_failure_locks_for_15_minutes() =>
        Assert.Equal((0, Now.AddMinutes(15)), SignInLockout.RegisterFailure(4, limit: 5, lockMinutes: 15, Now));

    [Fact]
    public void FRSEC01_Lock_ends_after_its_last_second()
    {
        var lockedUntil = Now.AddMinutes(15);

        Assert.True(SignInLockout.IsLocked(lockedUntil, lockedUntil.AddSeconds(-1)));
        Assert.False(SignInLockout.IsLocked(lockedUntil, lockedUntil));
        Assert.False(SignInLockout.IsLocked(null, Now));
    }

    [Theory]
    [InlineData(UserAccountStatus.Active, null, true)]
    [InlineData(UserAccountStatus.Active, 0, true)]
    [InlineData(UserAccountStatus.Active, -1, false)]
    [InlineData(UserAccountStatus.PendingVerification, null, false)]
    [InlineData(UserAccountStatus.Deactivated, null, false)]
    public void FRSEC04_Account_is_usable_while_active_and_until_its_last_day(
        UserAccountStatus status, int? expiresInDays, bool usable) =>
        Assert.Equal(usable, AccountStanding.IsUsable(new UserAccount
        {
            Status = status,
            ExpiresOn = expiresInDays is null ? null : Today.AddDays(expiresInDays.Value)
        }, Today));

    [Theory]
    [InlineData(0, null, false, true)]
    [InlineData(0, 0, false, true)]
    [InlineData(1, null, false, false)]
    [InlineData(-5, -1, false, false)]
    [InlineData(0, null, true, false)]
    public void FRSEC03_Role_counts_from_its_start_to_its_last_day(int startsIn, int? endsIn, bool revoked, bool inForce) =>
        Assert.Equal(inForce, RoleInForce.On(Today).Compile()(new UserRole
        {
            StartDate = Today.AddDays(startsIn),
            EndDate = endsIn is null ? null : Today.AddDays(endsIn.Value),
            RevokedAt = revoked ? Now : null
        }));
}
