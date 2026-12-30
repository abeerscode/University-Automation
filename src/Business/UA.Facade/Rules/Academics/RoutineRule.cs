using UA.Entities.Academics.Enums;

namespace UA.Facade.Rules.Academics;

/// <summary>One weekly class, as far as it can clash with another one.</summary>
/// <param name="Id">0 for a class that is not saved yet.</param>
/// <param name="To">The last day it holds.</param>
public sealed record WeeklyClass(int Id, DayOfWeek Day, TimeOnly Start, TimeOnly End, DateOnly From, DateOnly To, int FacultyId, int RoomId, int SectionId);

/// <summary>What two classes at the same time share.</summary>
[Flags]
public enum ClashKind
{
    None = 0,
    Teacher = 1,
    Room = 2,
    Section = 4
}

/// <summary>FR-ACA-11: the weekly classes of a section and their clashes.</summary>
public static class RoutineRule
{
    public const string RuleId = "FR-ACA-11";

    /// <summary>Compared by time and not by period, because departments may have different periods. A class that starts when another one ends does not clash.</summary>
    public static ClashKind FindClash(WeeklyClass one, WeeklyClass other)
    {
        if ((one.Id != 0 && one.Id == other.Id) || one.Day != other.Day || one.Start >= other.End || other.Start >= one.End || one.From > other.To || other.From > one.To)
            return ClashKind.None;
        return (one.FacultyId == other.FacultyId ? ClashKind.Teacher : ClashKind.None) | (one.RoomId == other.RoomId ? ClashKind.Room : ClashKind.None)
            | (one.SectionId == other.SectionId ? ClashKind.Section : ClashKind.None);
    }

    /// <summary>Only theory and sessional courses have classes (ACA2).</summary>
    public static bool HasClasses(CourseType type) => type is CourseType.Theory or CourseType.Sessional;

    /// <summary>The periods that a course uses: 60 minutes for theory, 90 for sessional (BR-06).</summary>
    public static ClassPeriodType PeriodsOf(CourseType type) => type == CourseType.Sessional ? ClassPeriodType.Sessional : ClassPeriodType.Theory;

    /// <summary>From which day a change holds. A class that was recorded already stays with the old slot.</summary>
    /// <param name="wanted">Null for as soon as possible.</param>
    /// <param name="lastRecorded">The last day on which the slot was held.</param>
    /// <returns>The reason why it cannot be that day, or null.</returns>
    public static string? FindStartProblem(DateOnly from, DateOnly today, DayRange teaching, DateOnly? lastRecorded) =>
        !teaching.Contains(from) ? "This day lies outside the teaching period of the semester. Choose a day of it."
        : from < today ? "A change of the routine starts today or later. Choose another day."
        : lastRecorded >= from ? "The class of this day is recorded already. Let the change start on a later day."
        : null;
}

/// <summary>BR-06, FR-ACA-11: the class periods of a department.</summary>
public static class ClassPeriodRule
{
    public const string RuleId = "BR-06";

    public static int MinutesOf(ClassPeriodType type) => type == ClassPeriodType.Theory ? 60 : 90;

    /// <summary>Returns the reason why the start times cannot be used, or null. Periods of the two types may overlap, because a section has only one of them at a time.</summary>
    public static string? FindProblem(ClassPeriodType type, IReadOnlyCollection<TimeOnly> starts)
    {
        var (name, minutes) = (type == ClassPeriodType.Theory ? "theory" : "sessional", MinutesOf(type));
        if (starts.Count == 0)
            return $"Enter at least one {name} period.";
        var ordered = starts.Order().ToList();
        if (ordered[^1].ToTimeSpan() + TimeSpan.FromMinutes(minutes) >= TimeSpan.FromDays(1))
            return $"The last {name} period ends after midnight. Let it start earlier.";
        return ordered.Zip(ordered.Skip(1)).Any(p => p.Second - p.First < TimeSpan.FromMinutes(minutes))
            ? $"Two {name} periods overlap: each has {minutes} minutes. Correct the start times." : null;
    }
}
