using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Administration;

namespace UA.Facade.Tests.Rules.Administration;

public class NoticeRuleTests
{
    private static readonly DateOnly Today = new(2027, 1, 10);

    [Theory]
    [InlineData(NoticeStatus.Published, null, false, true)]
    [InlineData(NoticeStatus.Published, 0, false, true)] // the last day is included
    [InlineData(NoticeStatus.Published, -1, false, false)]
    [InlineData(NoticeStatus.Published, null, true, false)]
    [InlineData(NoticeStatus.Draft, null, false, false)]
    [InlineData(NoticeStatus.PendingApproval, null, false, false)]
    [InlineData(NoticeStatus.Rejected, null, false, false)]
    [InlineData(NoticeStatus.Replaced, null, false, false)]
    public void FRSEC10_Only_a_published_notice_is_shown_until_its_last_day(NoticeStatus status, int? lastDay, bool isWithdrawn, bool isShown)
    {
        var version = new NoticeVersion
        {
            Status = status, ExpiresOn = lastDay is { } days ? Today.AddDays(days) : null,
            Notice = new Notice { WithdrawnAt = isWithdrawn ? DateTimeOffset.UnixEpoch : null }
        };
        Assert.Equal(isShown, NoticeRule.ShownOn(Today).Compile()(version));
    }

    [Fact]
    public void FRSEC10_A_public_notice_waits_for_approval()
    {
        Assert.Equal(NoticeStatus.PendingApproval, NoticeRule.Submitted(isPublic: true));
        Assert.Equal(NoticeStatus.Published, NoticeRule.Submitted(isPublic: false));
    }

    [Theory]
    [InlineData(NoticeStatus.Draft, 7, false, true)]
    [InlineData(NoticeStatus.Draft, 8, false, false)] // the draft of someone else
    [InlineData(NoticeStatus.PendingApproval, 7, false, false)]
    [InlineData(NoticeStatus.Published, 8, false, true)]
    [InlineData(NoticeStatus.Rejected, 8, false, true)]
    [InlineData(NoticeStatus.Published, 7, true, false)]
    public void FRSEC10_A_new_version_needs_a_decided_one_or_the_own_draft(NoticeStatus status, int userId, bool isWithdrawn, bool isAllowed) =>
        Assert.Equal(isAllowed, NoticeRule.FindChangeProblem(new Notice { WithdrawnAt = isWithdrawn ? DateTimeOffset.UnixEpoch : null },
            new NoticeVersion { Status = status, CreatedBy = 7 }, userId) is null);

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public void FRSEC10_The_last_day_is_not_in_the_past(int? lastDay, bool isAllowed) =>
        Assert.Equal(isAllowed, NoticeRule.FindExpiryProblem(lastDay is { } days ? Today.AddDays(days) : null, Today) is null);
}
