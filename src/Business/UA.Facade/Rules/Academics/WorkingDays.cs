namespace UA.Facade.Rules.Academics;

/// <summary>A span of days, both included.</summary>
public sealed record DayRange(DateOnly Start, DateOnly End)
{
    public bool Contains(DateOnly date) => date >= Start && date <= End;
}

/// <summary>A day of the week without classes or office work, from a date on.</summary>
/// <param name="To">The last day it holds; null while it has no end.</param>
public sealed record WeeklyHolidayRange(DayOfWeek Day, DateOnly From, DateOnly? To);

/// <summary>
/// The working days that BR-09, BR-24 and BR-36 count: every day that is neither a weekly holiday nor a holiday of the
/// academic calendar (ACA1, open point 4).
/// </summary>
public sealed class WorkingDays(IReadOnlyCollection<WeeklyHolidayRange> weekly, IReadOnlyCollection<DayRange> holidays)
{
    private const int SearchLimit = 1000;

    public bool IsWorkingDay(DateOnly date) =>
        !weekly.Any(w => w.Day == date.DayOfWeek && w.From <= date && (w.To is null || w.To >= date))
        && !holidays.Any(h => h.Contains(date));

    /// <summary>The working days of a span.</summary>
    public int Count(DayRange range)
    {
        var count = 0;
        for (var date = range.Start; date <= range.End; date = date.AddDays(1))
            if (IsWorkingDay(date))
                count++;
        return count;
    }

    /// <summary>The working day with this number, counted from a day on that counts itself when it is one. Null when there is none in the years after.</summary>
    /// <param name="number">1 for the first working day.</param>
    public DateOnly? Find(DateOnly from, int number)
    {
        var date = from;
        for (var step = 0; step < SearchLimit; step++, date = date.AddDays(1))
            if (IsWorkingDay(date) && --number == 0)
                return date;
        return null;
    }
}
