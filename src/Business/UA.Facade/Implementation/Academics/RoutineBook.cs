using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Framework.Constants;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Academics;

/// <summary>What the routine, the attendance and the offerings share about the weekly classes: reading, comparing, ending and telling. It never saves.</summary>
internal sealed class RoutineBook(
    IRepository<ClassRoutine> routines, IRepository<RoutineSlot> slots, IRepository<ClassSession> classes, IRepository<CalendarEvent> events, IRepository<Student> students, IRepository<FacultyMember> teachers,
    INotificationQueue notifications, IClock clock)
{
    /// <summary>The weekly classes that count, with everything that a page shows of them.</summary>
    public IQueryable<RoutineSlot> Whole() => slots.Query().Where(s => s.CancelledAt == null)
        .Include(s => s.Offering).ThenInclude(o => o.CurriculumCourse).ThenInclude(c => c.Course).Include(s => s.Faculty).ThenInclude(f => f.Employee).Include(s => s.Room)
        .Include(s => s.FirstPeriod).Include(s => s.LastPeriod).Include(s => s.ClassRoutine).ThenInclude(r => r.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program);

    /// <summary>Null while the calendar has no teaching period.</summary>
    public async Task<DayRange?> FindTeachingAsync(int termId, CancellationToken cancellationToken) =>
        await events.Query().Where(e => e.AcademicTermId == termId && e.EventType == CalendarEventType.Teaching).Select(e => new DayRange(e.StartDate, e.EndDate)).SingleOrDefaultAsync(cancellationToken);

    /// <summary>The clashes of some weekly classes with all others of the semester, in the whole university (FR-ACA-11).</summary>
    public async Task<IReadOnlyList<string>> FindClashesAsync(IReadOnlyList<RoutineSlot> mine, int termId, DayRange teaching, CancellationToken cancellationToken)
    {
        if (mine.Count == 0)
            return [];
        var (today, days) = (clock.Today, mine.Select(s => s.DayOfWeek).Distinct().ToList());
        var others = await Whole().AsNoTracking().Where(s => s.AcademicTermId == termId && days.Contains(s.DayOfWeek) && (s.EffectiveTo == null || s.EffectiveTo >= today)).ToListAsync(cancellationToken);
        var found = new List<string>();
        var seen = new HashSet<(int, int)>();
        foreach (var one in mine)
            foreach (var other in others)
                if (RoutineRule.FindClash(ToWeekly(one, teaching), ToWeekly(other, teaching)) is not ClashKind.None and var kind
                    && seen.Add((Math.Min(one.Id, other.Id), one.Id == 0 ? -other.Id : Math.Max(one.Id, other.Id))))
                    found.Add($"{Describe(one)} and {Describe(other)} have the same {Name(kind)} at the same time.");
        return found;
    }

    /// <summary>FR-ACA-12: what a make-up class meets on its day: weekly classes that are not cancelled, and other make-up classes.</summary>
    /// <param name="makeUp">With its offering, section, teacher and room.</param>
    public async Task<IReadOnlyList<string>> FindClashesAsync(ClassSession makeUp, CancellationToken cancellationToken)
    {
        var (termId, day, on) = (makeUp.Offering.AcademicTermId, makeUp.ClassDate, makeUp.ClassDate.DayOfWeek);
        WeeklyClass One(int id, TimeOnly start, TimeOnly end, int facultyId, int roomId, int sectionId) => new(id, on, start, end, day, day, facultyId, roomId, sectionId);
        var mine = One(0, makeUp.StartTime, makeUp.EndTime, makeUp.FacultyId, makeUp.RoomId, makeUp.Offering.SectionId);
        var weekly = await Whole().AsNoTracking().Where(s => s.AcademicTermId == termId && s.DayOfWeek == on && s.EffectiveFrom <= day && (s.EffectiveTo == null || s.EffectiveTo >= day)
            && !classes.Query().Any(c => c.RoutineSlotId == s.Id && c.ClassDate == day && c.Status == ClassStatus.Cancelled)).ToListAsync(cancellationToken);
        var others = await classes.Query().AsNoTracking().Include(c => c.Offering).ThenInclude(o => o.CurriculumCourse).ThenInclude(c => c.Course)
            .Include(c => c.Offering).ThenInclude(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program).Include(c => c.Faculty).ThenInclude(f => f.Employee).Include(c => c.Room)
            .Where(c => c.ClassDate == day && c.RoutineSlotId == null && c.Status != ClassStatus.Cancelled).ToListAsync(cancellationToken);
        return
        [
            .. weekly.Select(s => (Kind: RoutineRule.FindClash(mine, One(s.Id, s.FirstPeriod.StartTime, s.LastPeriod.EndTime, s.FacultyId, s.RoomId, s.ClassRoutine.SectionId)), Text: Describe(s)))
                .Concat(others.Select(c => (Kind: RoutineRule.FindClash(mine, One(-1, c.StartTime, c.EndTime, c.FacultyId, c.RoomId, c.Offering.SectionId)), Text: string.Create(CultureInfo.InvariantCulture,
                    $"The make-up class of {c.Offering.CurriculumCourse.Course.Code} of {NameOf(c.Offering.Section)} ({c.StartTime:h:mm tt} to {c.EndTime:h:mm tt}, {c.Faculty.Employee.NameEnglish}, {NameOf(c.Room)})"))))
                .Where(c => c.Kind != ClashKind.None).Select(c => $"{c.Text} has the same {Name(c.Kind)} at the same time.")
        ];
    }

    /// <summary>FR-ACA-18: a cancelled or make-up class of a coming day changes the routine of the section.</summary>
    public async Task TellClassAsync(Offering offering, int facultyId, CancellationToken cancellationToken)
    {
        var (termId, sectionId) = (offering.AcademicTermId, offering.SectionId);
        if (await routines.Query().AsNoTracking().SingleOrDefaultAsync(r => r.AcademicTermId == termId && r.SectionId == sectionId, cancellationToken) is { } routine)
            await TellChangeAsync(routine, [facultyId], cancellationToken);
    }

    /// <summary>The last day on which the slot was held; a cancelled class does not hinder a change.</summary>
    public async Task<DateOnly?> FindLastHeldAsync(int slotId, CancellationToken cancellationToken) =>
        await classes.Query().Where(c => c.RoutineSlotId == slotId && c.Status == ClassStatus.Held).MaxAsync(c => (DateOnly?)c.ClassDate, cancellationToken);

    /// <summary>The slot holds until the day before.</summary>
    public void End(RoutineSlot slot, DateOnly from)
    {
        if (slot.EffectiveFrom >= from)
            slot.CancelledAt = clock.Now;
        else if (slot.EffectiveTo is null || slot.EffectiveTo >= from)
            slot.EffectiveTo = from.AddDays(-1);
    }

    /// <summary>Q-39: a cancelled offering has no classes any more. What was recorded stays.</summary>
    public async Task EndOfferingAsync(int offeringId, string reason, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var running = await slots.Query().Include(s => s.ClassRoutine).Where(s => s.OfferingId == offeringId && s.CancelledAt == null && (s.EffectiveTo == null || s.EffectiveTo >= today))
            .ToListAsync(cancellationToken);
        foreach (var slot in running)
            End(slot, await FindLastHeldAsync(slot.Id, cancellationToken) >= today ? today.AddDays(1) : today);
        foreach (var planned in await classes.Query().Where(c => c.OfferingId == offeringId && c.Status == ClassStatus.Planned).ToListAsync(cancellationToken))
            (planned.Status, planned.CancellationReason, planned.RecordedAt) = (ClassStatus.Cancelled, reason.Length <= 500 ? reason : reason[..500], clock.Now);
        foreach (var group in running.GroupBy(s => s.ClassRoutineId))
            await ChangeAsync(group.First().ClassRoutine, [.. group.Select(s => s.FacultyId)], cancellationToken);
    }

    /// <summary>Weekly classes that begin with the teaching follow its start in the calendar.</summary>
    public async Task MoveStartAsync(int termId, DateOnly before, DateOnly after, CancellationToken cancellationToken)
    {
        foreach (var slot in await slots.Query().Include(s => s.ClassRoutine).Where(s => s.AcademicTermId == termId && s.CancelledAt == null && (s.EffectiveFrom == before || s.EffectiveFrom < after))
            .ToListAsync(cancellationToken))
        {
            routines.Update(slot.ClassRoutine);
            if (slot.EffectiveTo < after)
                slot.CancelledAt = clock.Now; // it ends before the first class
            else
                slot.EffectiveFrom = after;
        }
    }

    /// <summary>Writes the routine of changed classes, so that its RowVersion finds a second person (SR-12), and tells the people concerned.</summary>
    public async Task ChangeAsync(ClassRoutine routine, IReadOnlyCollection<int> facultyIds, CancellationToken cancellationToken)
    {
        routines.Update(routine);
        await TellChangeAsync(routine, facultyIds, cancellationToken);
    }

    /// <summary>FR-ACA-18: tells the students of the section and the teachers. Not while the routine is a draft. Once per saved change: the queue does not see a message that is not saved yet.</summary>
    public async Task TellChangeAsync(ClassRoutine routine, IReadOnlyCollection<int> facultyIds, CancellationToken cancellationToken)
    {
        if (routine.PublishedAt is not null)
            await TellAsync(routine, NotificationEventCodes.RoutineChanged, string.Create(CultureInfo.InvariantCulture, $"Routine:{routine.Id}:{clock.Now:yyyyMMddHHmmss}"), facultyIds, cancellationToken);
    }

    public async Task TellAsync(ClassRoutine routine, string code, string key, IReadOnlyCollection<int> facultyIds, CancellationToken cancellationToken)
    {
        var (sectionId, termId) = (routine.SectionId, routine.AcademicTermId);
        var name = await events.Query().Where(e => e.AcademicTermId == termId).Select(e => new { e.AcademicTerm.CalendarYear, e.AcademicTerm.SemesterNo }).FirstOrDefaultAsync(cancellationToken);
        var values = new Dictionary<string, string> { ["YearSemester"] = string.Create(CultureInfo.InvariantCulture, $"{name?.CalendarYear}, Semester {name?.SemesterNo}") };
        var accounts = await students.Query().Where(s => s.SectionId == sectionId && s.Status == StudentStatus.Active).Select(s => s.UserAccount).ToListAsync(cancellationToken);
        accounts.AddRange(await teachers.Query().Where(t => facultyIds.Contains(t.Id)).Select(t => t.Employee.UserAccount).ToListAsync(cancellationToken));
        foreach (var account in accounts)
            await notifications.EnqueueAsync(account, code, key, values, cancellationToken: cancellationToken);
    }

    public static WeeklyClass ToWeekly(RoutineSlot slot, DayRange teaching) => new(
        slot.Id, slot.DayOfWeek, slot.FirstPeriod.StartTime, slot.LastPeriod.EndTime, slot.EffectiveFrom, slot.EffectiveTo ?? teaching.End, slot.FacultyId, slot.RoomId, slot.ClassRoutine.SectionId);

    public static RoutineSlotDto ToDto(RoutineSlot slot) => new(
        slot.Id, slot.DayOfWeek, slot.FirstPeriod.StartTime, slot.LastPeriod.EndTime, slot.Offering.CurriculumCourse.Course.Code, slot.Offering.CurriculumCourse.Title,
        slot.Offering.CurriculumCourse.CourseType.ToString(), NameOf(slot.ClassRoutine.Section), slot.Faculty.Employee.NameEnglish, NameOf(slot.Room), slot.EffectiveFrom, slot.EffectiveTo);

    /// <summary>A make-up class on its day.</summary>
    /// <param name="makeUp">With its offering, section, teacher and room.</param>
    public static RoutineSlotDto ToDto(ClassSession makeUp) => new(
        0, makeUp.ClassDate.DayOfWeek, makeUp.StartTime, makeUp.EndTime, makeUp.Offering.CurriculumCourse.Course.Code, makeUp.Offering.CurriculumCourse.Title,
        makeUp.Offering.CurriculumCourse.CourseType.ToString(), NameOf(makeUp.Offering.Section), makeUp.Faculty.Employee.NameEnglish, NameOf(makeUp.Room), makeUp.ClassDate, makeUp.ClassDate);

    /// <summary>Sunday first, as the university week.</summary>
    public static IReadOnlyList<RoutineSlotDto> ToWeek(IEnumerable<RoutineSlot> all) => [.. all.Select(ToDto).OrderBy(s => s.Day).ThenBy(s => s.Start).ThenBy(s => s.StartsOn).ThenBy(s => s.Class, StringComparer.Ordinal)];

    public static string NameOf(Section section) => string.Create(CultureInfo.InvariantCulture, $"{section.Batch.Program.Code} {section.Batch.AdmissionYear} {section.Name}");

    public static string NameOf(Room room) => $"{room.Name}, {room.Building}";

    private static string Describe(RoutineSlot slot) => string.Create(CultureInfo.InvariantCulture,
        $"{slot.Offering.CurriculumCourse.Course.Code} of {NameOf(slot.ClassRoutine.Section)} ({slot.DayOfWeek}, {slot.FirstPeriod.StartTime:h:mm tt} to {slot.LastPeriod.EndTime:h:mm tt}, {slot.Faculty.Employee.NameEnglish}, {NameOf(slot.Room)})");

    private static string Name(ClashKind kind)
    {
        List<string> parts = [.. Enum.GetValues<ClashKind>().Where(k => k != ClashKind.None && kind.HasFlag(k)).Select(k => k.ToString().ToLowerInvariant())];
        return parts.Count == 1 ? parts[0] : $"{string.Join(", ", parts.SkipLast(1))} and {parts[^1]}";
    }
}
