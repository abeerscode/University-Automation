using UA.Facade.Rules.Administration;

namespace UA.Facade.Tests.Rules.Administration;

public class BackupRuleTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 9, 0, 0, TimeSpan.FromHours(6));

    private static DateTimeOffset At(int day, int hour, int minute = 0) => new(2027, 1, day, hour, minute, 0, TimeSpan.FromHours(6));

    [Fact]
    public void NFRAVL02_The_first_full_backup_is_due_at_once() => Assert.True(BackupRule.IsFullDue(Now, 2, null, null));

    [Theory]
    [InlineData(1, 59, false)]
    [InlineData(2, 0, true)]
    [InlineData(9, 0, true)]
    public void NFRAVL02_The_daily_full_backup_is_due_from_the_chosen_hour(int hour, int minute, bool isDue) =>
        Assert.Equal(isDue, BackupRule.IsFullDue(At(10, hour, minute), 2, At(9, 2, 1), null));

    [Fact]
    public void NFRAVL02_One_full_backup_a_day_is_enough() => Assert.False(BackupRule.IsFullDue(At(10, 23), 2, At(10, 2), null));

    [Fact]
    public void NFRAVL02_A_backup_at_another_hour_does_not_move_the_daily_one()
    {
        // Made by hand at 10:00, while the daily one is set to 22:00.
        Assert.False(BackupRule.IsFullDue(At(9, 21, 59), 22, At(9, 10), null));
        Assert.True(BackupRule.IsFullDue(At(9, 22), 22, At(9, 10), null));
        Assert.False(BackupRule.IsFullDue(At(10, 10), 22, At(9, 22), null));
        Assert.True(BackupRule.IsFullDue(At(10, 0, 30), 22, At(9, 10), null));
    }

    [Fact]
    public void NFRAVL02_A_failed_log_backup_needs_a_new_chain_once_logs_work_again()
    {
        Assert.False(BackupRule.NeedsNewChain(At(10, 12), At(10, 2), At(10, 5), null, null));
        Assert.False(BackupRule.NeedsNewChain(At(10, 12), At(10, 2), At(10, 5), At(10, 6), null));
        Assert.True(BackupRule.NeedsNewChain(At(10, 12), At(10, 2), At(10, 7), At(10, 6), null));
        Assert.False(BackupRule.NeedsNewChain(At(10, 12), At(10, 8), At(10, 9), At(10, 6), null));
        Assert.False(BackupRule.NeedsNewChain(At(10, 12), At(10, 2), At(10, 7), At(10, 6), At(10, 11, 46)));
        Assert.True(BackupRule.NeedsNewChain(At(10, 12), At(10, 2), At(10, 7), At(10, 6), At(10, 11, 45)));
    }

    [Fact]
    public void NFRAVL02_After_a_failure_the_next_attempt_waits_15_minutes()
    {
        Assert.False(BackupRule.IsFullDue(At(10, 2, 14), 2, At(9, 2), At(10, 2)));
        Assert.True(BackupRule.IsFullDue(At(10, 2, 15), 2, At(9, 2), At(10, 2)));
        Assert.False(BackupRule.IsLogDue(At(10, 2, 14), At(9, 2), At(10, 0), At(10, 2)));
        Assert.True(BackupRule.IsLogDue(At(10, 2, 15), At(9, 2), At(10, 0), At(10, 2)));
    }

    [Fact]
    public void NFRAVL02_A_log_backup_is_due_before_the_hour_is_over_and_only_after_a_full_one()
    {
        Assert.False(BackupRule.IsLogDue(Now, null, null, null));
        Assert.False(BackupRule.IsLogDue(At(10, 9, 54), At(10, 2), At(10, 9), null));
        Assert.True(BackupRule.IsLogDue(At(10, 9, 55), At(10, 2), At(10, 9), null));
        Assert.True(BackupRule.IsLogDue(At(10, 2, 55), At(10, 2), null, null));
    }

    [Fact]
    public void NFRAVL03_The_first_full_backup_of_a_month_is_the_monthly_copy()
    {
        Assert.True(BackupRule.IsMonthly(Now, [Now.AddMonths(-1), Now.AddYears(-1)]));
        Assert.False(BackupRule.IsMonthly(Now, [At(1, 2)]));
    }

    [Fact]
    public void NFRAVL03_30_daily_and_12_monthly_copies_stay_with_the_logs_of_the_daily_ones()
    {
        // 400 days with one full backup at 02:00 and one log backup at 03:00.
        List<BackupFact> backups = [];
        var first = Now.AddDays(-399).Date;
        for (var day = 0; day < 400; day++)
        {
            var date = new DateTimeOffset(first.AddDays(day).AddHours(2), TimeSpan.FromHours(6));
            backups.Add(new BackupFact(day * 2, true, date.Day == 1, date));
            backups.Add(new BackupFact((day * 2) + 1, false, false, date.AddHours(1)));
        }

        var removed = BackupRule.FindRemovable(backups).ToHashSet();

        var kept = backups.Where(b => !removed.Contains(b.Id)).ToList();
        Assert.Equal(30, kept.Where(b => b.IsFull).Select(b => b.StartedAt.Date).Count(d => d > Now.Date.AddDays(-30)));
        Assert.Equal(12, kept.Count(b => b.IsMonthly));
        Assert.Equal(30, kept.Count(b => !b.IsFull));
        Assert.All(kept.Where(b => b.IsFull && !b.IsMonthly), b => Assert.True(b.StartedAt.Date > Now.Date.AddDays(-30)));
    }

    [Fact]
    public void NFRAVL03_Copies_are_counted_so_old_ones_stay_when_the_backups_stopped()
    {
        var backups = Enumerable.Range(0, 29).Select(i => new BackupFact(i, true, false, Now.AddYears(-2).AddDays(-i))).ToList();

        Assert.Empty(BackupRule.FindRemovable(backups));
    }

    [Fact]
    public void NFRAVL03_Two_backups_on_one_day_are_one_daily_copy()
    {
        var backups = Enumerable.Range(0, 30).Select(i => new BackupFact(i, true, false, Now.AddDays(-i))).ToList();
        backups.Add(new BackupFact(100, true, false, Now.AddHours(2)));

        Assert.Empty(BackupRule.FindRemovable(backups));
    }

    [Fact]
    public void NFRAVL03_A_restore_test_is_due_once_in_each_quarter()
    {
        var firstOfApril = new DateTimeOffset(2027, 4, 1, 0, 0, 0, TimeSpan.FromHours(6));
        Assert.True(BackupRule.IsTestDue(Now, null));
        Assert.False(BackupRule.IsTestDue(firstOfApril.AddSeconds(-1), At(1, 0)));
        Assert.True(BackupRule.IsTestDue(firstOfApril, firstOfApril.AddSeconds(-1)));
        Assert.True(BackupRule.IsTestDue(Now, Now.AddYears(-1)));
    }

    [Fact]
    public void FRSEC13_Nothing_is_wrong_when_every_backup_is_recent() =>
        Assert.Empty(BackupRule.FindProblems(new BackupFacts(true, true, At(10, 2), At(10, 8, 30), At(5, 2), null), Now));

    [Fact]
    public void FRSEC13_Each_problem_is_named()
    {
        Assert.Contains("no backup folder is set", Assert.Single(BackupRule.FindProblems(new BackupFacts(false, false, null, null, null, null), Now)));
        Assert.Contains("no full backup yet", BackupRule.FindProblems(new BackupFacts(true, true, null, null, null, null), Now)[0]);

        var problems = BackupRule.FindProblems(new BackupFacts(true, true, At(9, 2), At(10, 7), Now.AddMonths(-4), At(10, 6)), Now);
        Assert.Equal(4, problems.Count);
        Assert.Contains("full backup is more than a day old", problems[0]);
        Assert.Contains("log backup is more than an hour old", problems[1]);
        Assert.Contains("not copied to the other place", problems[2]);
        Assert.Contains("No restore test", problems[3]);
        Assert.Contains("no off-site folder", BackupRule.FindProblems(new BackupFacts(true, false, At(10, 2), At(10, 8, 30), Now, null), Now)[0]);
    }
}
