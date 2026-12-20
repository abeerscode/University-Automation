namespace UA.Facade.Rules.Administration;

/// <summary>One successful backup, as the rules need it.</summary>
public sealed record BackupFact(int Id, bool IsFull, bool IsMonthly, DateTimeOffset StartedAt);

/// <summary>What the status page looks at. A null time means "never".</summary>
public sealed record BackupFacts(
    bool IsSetUp, bool HasOffsiteFolder, DateTimeOffset? LastFull, DateTimeOffset? LastLog, DateTimeOffset? LastTest,
    DateTimeOffset? OldestWithoutOffsiteCopy);

/// <summary>When backups are due and how long they are kept (NFR-AVL-02, NFR-AVL-03).</summary>
public static class BackupRule
{
    public const int DailyCopies = 30;
    public const int MonthlyCopies = 12;

    /// <summary>A little less than the hour of NFR-AVL-02, because the work itself and its start take some time.</summary>
    private static readonly TimeSpan LogInterval = TimeSpan.FromMinutes(55);

    private static readonly TimeSpan RecoveryPoint = TimeSpan.FromHours(1);

    /// <summary>A day, and some time for the backup itself.</summary>
    private static readonly TimeSpan FullIsLateAfter = TimeSpan.FromHours(26);

    private static readonly TimeSpan OffsiteIsLateAfter = TimeSpan.FromHours(2);

    private static readonly TimeSpan PauseAfterFailure = TimeSpan.FromMinutes(15);

    /// <summary>NFR-AVL-02: one full backup a day from the chosen hour on; the very first at once.</summary>
    public static bool IsFullDue(DateTimeOffset now, int dailyHour, DateTimeOffset? lastFull, DateTimeOffset? lastFailure)
    {
        if (IsPausing(now, lastFailure))
            return false;

        var today = new DateTimeOffset(now.Date.AddHours(dailyHour), now.Offset);
        return lastFull is not { } last || last < (now >= today ? today : today.AddDays(-1));
    }

    /// <summary>
    /// NFR-AVL-02: a failed log backup may have left a gap, and then no later one can be restored. Once log backups work again,
    /// a new full backup starts a new chain.
    /// </summary>
    public static bool NeedsNewChain(
        DateTimeOffset now, DateTimeOffset? lastFull, DateTimeOffset? lastLog, DateTimeOffset? lastFailedLog, DateTimeOffset? lastFailedFull) =>
        !IsPausing(now, lastFailedFull) && lastFailedLog is { } failed && failed > lastFull && lastLog > failed;

    /// <summary>NFR-AVL-02: a log backup every hour. The first needs a full backup before it.</summary>
    public static bool IsLogDue(DateTimeOffset now, DateTimeOffset? lastFull, DateTimeOffset? lastLog, DateTimeOffset? lastFailure) =>
        lastFull is { } full && !IsPausing(now, lastFailure) && now - (lastLog ?? full) >= LogInterval;

    private static bool IsPausing(DateTimeOffset now, DateTimeOffset? lastFailure) =>
        lastFailure is { } failure && now - failure < PauseAfterFailure;

    /// <summary>NFR-AVL-03: the first full backup of a month is its monthly copy.</summary>
    public static bool IsMonthly(DateTimeOffset startedAt, IEnumerable<DateTimeOffset> monthlyCopies) =>
        !monthlyCopies.Any(copy => copy.Year == startedAt.Year && copy.Month == startedAt.Month);

    /// <summary>
    /// NFR-AVL-03: the files that may go. Copies are counted, not aged: when the backups stop, the old ones stay. The log
    /// backups stay as long as the daily copies, so that every moment of those days can be restored.
    /// </summary>
    /// <param name="backups">The successful backups whose files exist.</param>
    public static IReadOnlyList<int> FindRemovable(IReadOnlyCollection<BackupFact> backups)
    {
        var days = backups.Where(b => b.IsFull).Select(b => b.StartedAt.Date).Distinct().OrderDescending().Take(DailyCopies).ToList();
        if (days.Count < DailyCopies)
            return [];

        var keptFrom = days[^1];
        var keptMonthly = backups.Where(b => b.IsMonthly).OrderByDescending(b => b.StartedAt).Take(MonthlyCopies).Select(b => b.Id).ToHashSet();
        var oldestDaily = backups.Where(b => b.IsFull && b.StartedAt.Date >= keptFrom).Min(b => b.StartedAt);
        return [.. backups
            .Where(b => b.IsFull ? b.StartedAt.Date < keptFrom && !keptMonthly.Contains(b.Id) : b.StartedAt < oldestDaily)
            .Select(b => b.Id)];
    }

    /// <summary>NFR-AVL-03: every quarter of the year needs one successful restore test.</summary>
    public static bool IsTestDue(DateTimeOffset now, DateTimeOffset? lastTest) =>
        lastTest is not { } last || (last.Year, (last.Month - 1) / 3) != (now.Year, (now.Month - 1) / 3);

    /// <summary>FR-SEC-13: what is wrong with the backups, each with what to do (NFR-USA-04).</summary>
    public static IReadOnlyList<string> FindProblems(BackupFacts facts, DateTimeOffset now)
    {
        if (!facts.IsSetUp)
            return ["No backup is made, because no backup folder is set. Set it as docs/operations/backup-and-restore.md describes, and start the site again."];

        List<string> problems = [];
        if (facts.LastFull is not { } full)
            problems.Add("There is no full backup yet. Wait for the first one, or press \"Back up now\".");
        else if (now - full > FullIsLateAfter)
            problems.Add("The last full backup is more than a day old. Look at the error of the last job, put it right and press \"Back up now\".");
        if (facts.LastFull is { } start && now - (facts.LastLog ?? start) > RecoveryPoint + LogIsLateAfter)
            problems.Add("The last log backup is more than an hour old, so a failure now would lose more than an hour of work. Look at the error of the last job.");
        if (!facts.HasOffsiteFolder)
            problems.Add("The backups have no copy at another place, because no off-site folder is set. Set Backup__OffsiteFolder.");
        else if (facts.OldestWithoutOffsiteCopy is { } waiting && now - waiting > OffsiteIsLateAfter)
            problems.Add("Some backups are not copied to the other place. Check that the off-site folder is connected and has room, and that the site may read the backup files.");
        if (facts.LastFull is not null && IsTestDue(now, facts.LastTest))
            problems.Add("No restore test succeeded in this quarter of the year. Press \"Test a restore\" at a quiet hour.");
        return problems;
    }

    /// <summary>The time a log backup itself may take before the page warns.</summary>
    private static readonly TimeSpan LogIsLateAfter = TimeSpan.FromMinutes(5);
}
