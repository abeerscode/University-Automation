using UA.Facade.Rules.Academics;

namespace UA.Facade.Rules.Examinations;

/// <summary>A paper that needs a sitting.</summary>
/// <param name="Id">The course of the examination.</param>
/// <param name="BatchIds">The batches that take the course now. All sections of a batch sit it together, so no two papers of a batch are on one day (BR-29).</param>
/// <param name="Students">Everybody who sits it, with retake and improvement students.</param>
public sealed record PaperToPlan(int Id, IReadOnlyCollection<int> BatchIds, string Code, IReadOnlyCollection<string> Students);

/// <summary>The time of a sitting, the same on each day.</summary>
public readonly record struct SittingTime(TimeOnly Start, TimeOnly End)
{
    public bool Overlaps(SittingTime other) => Start < other.End && other.Start < End;
}

/// <param name="IsFixed">Placed by hand; the plan goes around it.</param>
public sealed record PlannedPaper(int PaperId, DateOnly Date, SittingTime Time, bool IsFixed = false);

/// <param name="Unplaced">Papers for which no day had room.</param>
public sealed record RoutinePlan(IReadOnlyList<PlannedPaper> Papers, IReadOnlyList<PaperToPlan> Unplaced);

/// <summary>FR-EXM-06, BR-29: the routine of the semester-final examinations.</summary>
public static class ExamRoutineRule
{
    public const string RuleId = "BR-29";

    /// <summary>On a form; more than a day has room for.</summary>
    public const int MaxSittings = 3;

    /// <summary>
    /// Spreads the papers of each batch evenly over the days. No batch sits twice on a day, and nobody lacks a seat. Between equal days the one with the fewest clashes
    /// of single students wins; what stays is for the make-up days (BR-34).
    /// </summary>
    /// <param name="papers">Every paper, also the fixed ones.</param>
    /// <param name="days">The days of the examination period on which examinations can be, in order.</param>
    /// <param name="times">The sittings of a day.</param>
    /// <param name="seats">The seats of all halls together.</param>
    /// <param name="planned">What stays where it is.</param>
    public static RoutinePlan Plan(IReadOnlyCollection<PaperToPlan> papers, IReadOnlyList<DateOnly> days, IReadOnlyList<SittingTime> times, int seats, IReadOnlyCollection<PlannedPaper> planned)
    {
        var byId = papers.ToDictionary(p => p.Id);
        List<PlannedPaper> result = [.. planned.Where(p => byId.ContainsKey(p.PaperId))];
        var unplaced = new List<PaperToPlan>();
        var open = papers.Where(p => result.TrueForAll(r => r.PaperId != p.Id)).GroupBy(p => p.BatchIds.DefaultIfEmpty().Min())
            .OrderByDescending(g => g.Count()).ThenByDescending(g => g.Max(p => p.Students.Count)).ThenBy(g => g.Key);
        foreach (var batch in open)
        {
            List<PaperToPlan> own = [.. batch.OrderBy(p => p.Code, StringComparer.Ordinal).ThenBy(p => p.Id)];
            for (var i = 0; i < own.Count; i++)
            {
                var wanted = own.Count == 1 ? 0 : (double)i * (days.Count - 1) / (own.Count - 1);
                var best = days.SelectMany((day, no) => times.Select(time => (Day: day, No: no, Time: time)))
                    .Where(at => FindProblem(own[i], at.Day, at.Time, byId, result, seats) is null)
                    .OrderBy(at => Math.Round(Math.Abs(at.No - wanted))).ThenBy(at => CountClashes(own[i], at.Day, at.Time, byId, result))
                    .ThenBy(at => CountStudents(at.Day, at.Time, byId, result)).ThenBy(at => at.Day).ThenBy(at => at.Time.Start).Cast<(DateOnly Day, int No, SittingTime Time)?>().FirstOrDefault();
                if (best is { } found)
                    result.Add(new PlannedPaper(own[i].Id, found.Day, found.Time));
                else
                    unplaced.Add(own[i]);
            }
        }

        return new RoutinePlan([.. result.OrderBy(r => r.Date).ThenBy(r => r.Time.Start).ThenBy(r => byId[r.PaperId].Code, StringComparer.Ordinal)], unplaced);
    }

    /// <summary>Whether a paper can be sat then. Returns the reason to refuse, or null.</summary>
    /// <param name="paper">The paper.</param>
    /// <param name="day">The day.</param>
    /// <param name="time">From when to when.</param>
    /// <param name="papers">Every paper by its ID.</param>
    /// <param name="planned">The rest of the plan; the paper itself is ignored in it.</param>
    /// <param name="seats">The seats of all halls together.</param>
    public static string? FindProblem(PaperToPlan paper, DateOnly day, SittingTime time, IReadOnlyDictionary<int, PaperToPlan> papers, IReadOnlyCollection<PlannedPaper> planned, int seats)
    {
        var others = planned.Where(p => p.PaperId != paper.Id && p.Date == day).ToList();
        if (others.Find(p => papers[p.PaperId].BatchIds.Intersect(paper.BatchIds).Any()) is { } twice)
            return $"The batch sits {papers[twice.PaperId].Code} on this day already, and it can sit only one paper a day. Choose another day.";
        var together = others.Where(p => p.Time.Overlaps(time)).Sum(p => papers[p.PaperId].Students.Count);
        return together + paper.Students.Count > seats
            ? $"The halls have {seats} seats, and {together + paper.Students.Count} students would sit at this time. Choose another time." : null;
    }

    /// <summary>How many students sit another paper at the same time (BR-34).</summary>
    public static int CountClashes(PaperToPlan paper, DateOnly day, SittingTime time, IReadOnlyDictionary<int, PaperToPlan> papers, IReadOnlyCollection<PlannedPaper> planned) =>
        planned.Where(p => p.PaperId != paper.Id && p.Date == day && p.Time.Overlaps(time)).Sum(p => papers[p.PaperId].Students.Intersect(paper.Students).Count());

    /// <summary>The sittings of a day. Returns the reason to refuse, or null.</summary>
    public static string? FindTimesProblem(IReadOnlyList<SittingTime> times)
    {
        if (times.Count == 0)
            return "Enter when the examinations of a day start and end.";
        if (times.Any(t => t.End <= t.Start))
            return "A sitting ends before it starts. Correct the times.";
        return times.Where((t, i) => times.Skip(i + 1).Any(t.Overlaps)).Any() ? "Two sittings of the day overlap. Correct the times." : null;
    }

    /// <summary>The sittings of a day that a plan uses, the most used first where two of them overlap: single papers can have a time of their own.</summary>
    public static IReadOnlyList<SittingTime> TimesOf(IReadOnlyCollection<PlannedPaper> planned)
    {
        var times = new List<SittingTime>();
        foreach (var time in planned.GroupBy(p => p.Time).OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Start).Select(g => g.Key))
            if (times.Count < MaxSittings && !times.Exists(time.Overlaps))
                times.Add(time);
        return [.. times.OrderBy(t => t.Start)];
    }

    /// <summary>The seats that a hall gives: never more than its capacity.</summary>
    public static int SeatsOf(int rows, int columns, int capacity) => Math.Min(rows * columns, capacity);

    /// <summary>The days of the examination period without the holidays of the calendar.</summary>
    /// <param name="period">The examination period.</param>
    /// <param name="isHoliday">Whether a day is a weekly or a declared holiday.</param>
    public static IReadOnlyList<DateOnly> DaysOf(DayRange period, Func<DateOnly, bool> isHoliday) =>
        [.. Enumerable.Range(0, period.End.DayNumber - period.Start.DayNumber + 1).Select(period.Start.AddDays).Where(day => !isHoliday(day))];

    private static int CountStudents(DateOnly day, SittingTime time, Dictionary<int, PaperToPlan> papers, List<PlannedPaper> planned) =>
        planned.Where(p => p.Date == day && p.Time.Overlaps(time)).Sum(p => papers[p.PaperId].Students.Count);
}
