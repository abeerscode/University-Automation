using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>What the make-up days of the examinations need (FR-EXM-07, BR-34, Q-35). It never saves.</summary>
internal sealed class ExamMakeUpBook(
    IRepository<ExamEntryCourse> entries, IRepository<ExamSlot> slots, IRepository<ExamSitting> sittings, IRepository<CalendarEvent> calendar, IRepository<WeeklyHoliday> weeklyHolidays,
    INotificationQueue notifications, IClock clock)
{
    /// <summary>The lines of all students with a form for this examination, also those for another examination that runs at the same time.</summary>
    public Task<List<ExamEntryCourse>> FindEntriesAsync(int eventId, CancellationToken cancellationToken) => entries.Query().AsSplitQuery()
        .Include(l => l.ExamEntryForm).ThenInclude(f => f.Student).ThenInclude(s => s.UserAccount).Include(l => l.ExamCourse).ThenInclude(c => c.CurriculumCourse).ThenInclude(c => c.Course)
        .Include(l => l.ExamCourse).ThenInclude(c => c.Sittings.Where(s => s.CancelledAt == null)).ThenInclude(s => s.ExamSlot).Include(l => l.MakeUpSitting).ThenInclude(s => s!.ExamSlot)
        .Where(l => l.RemovedAt == null && l.ExamEntryForm.CancelledAt == null && (l.ExamEventId == eventId || (l.ExamCourse.ExamEvent.CancelledAt == null
            && l.ExamCourse.Sittings.Any(s => s.CancelledAt == null && slots.Query().Any(o => o.ExamEventId == eventId && o.CancelledAt == null && o.ExamDate == s.ExamSlot.ExamDate))
            && entries.Query().Any(o => o.ExamEventId == eventId && o.RemovedAt == null && o.ExamEntryForm.CancelledAt == null && o.ExamEntryForm.StudentId == l.ExamEntryForm.StudentId))))
        .ToListAsync(cancellationToken);

    /// <summary>Where the student sits the paper: on the make-up day, or at the ordinary time. Null while the paper has no day.</summary>
    public static ExamSitting? SittingOf(ExamEntryCourse line) =>
        line.MakeUpSitting is { CancelledAt: null } makeUp ? makeUp : line.ExamCourse.Sittings.SingleOrDefault(s => s.CancelledAt is null && !s.IsMakeUp);

    public static StudentSitting? ToSitting(ExamEntryCourse line, ExamSitting? sitting) => sitting is null ? null : new StudentSitting(line.Id, line.ExamEntryForm.StudentId, line.ExamCourseId,
        line.ExamCourse.CurriculumCourse.Course.Code, line.EntryType == ExamEntryType.Regular, sitting.IsMakeUp, sitting.ExamSlot.ExamDate, new SittingTime(sitting.ExamSlot.StartTime, sitting.ExamSlot.EndTime));

    /// <summary>The make-up days of the semester without holidays.</summary>
    public async Task<IReadOnlyList<DateOnly>> FindDaysAsync(int termId, CancellationToken cancellationToken)
    {
        var dates = await calendar.Query().AsNoTracking().Where(d => d.AcademicTermId == termId && d.CancelledAt == null).ToListAsync(cancellationToken);
        var weekly = await weeklyHolidays.Query().AsNoTracking().ToListAsync(cancellationToken);
        var working = new WorkingDays([.. weekly.Select(w => new WeeklyHolidayRange(w.DayOfWeek, w.EffectiveFrom, w.EffectiveTo))],
            [.. dates.Where(d => d.EventType == CalendarEventType.Holiday).Select(d => new DayRange(d.StartDate, d.EndDate))]);
        return dates.Find(d => d.EventType == CalendarEventType.MakeUpDays) is not { } days ? []
            : ExamRoutineRule.DaysOf(new DayRange(days.StartDate, days.EndDate), day => !working.IsWorkingDay(day));
    }

    /// <summary>Gives these lines, all of one paper, a sitting on a make-up day. What their earlier make-up sitting leaves empty is closed.</summary>
    public async Task PutAsync(int eventId, IReadOnlyCollection<ExamEntryCourse> lines, DateOnly day, SittingTime time, CancellationToken cancellationToken)
    {
        var courseId = lines.First().ExamCourseId;
        var slot = await slots.Query().Include(s => s.Sittings).SingleOrDefaultAsync(s => s.ExamEventId == eventId && s.CancelledAt == null && s.IsMakeUp && s.ExamDate == day
            && s.StartTime == time.Start && s.EndTime == time.End, cancellationToken);
        if (slot is null)
        {
            slot = new ExamSlot { ExamEventId = eventId, ExamDate = day, StartTime = time.Start, EndTime = time.End, IsMakeUp = true };
            await slots.AddAsync(slot, cancellationToken);
        }

        var sitting = slot.Sittings.SingleOrDefault(s => s.CancelledAt is null && s.ExamCourseId == courseId);
        if (sitting is null)
        {
            sitting = new ExamSitting { ExamSlot = slot, ExamCourseId = courseId, ExamEventId = eventId, IsMakeUp = true };
            await sittings.AddAsync(sitting, cancellationToken);
        }

        var earlier = lines.Select(l => l.MakeUpSitting).OfType<ExamSitting>().Where(s => s != sitting).Distinct().ToList();
        foreach (var line in lines)
            line.MakeUpSitting = sitting;
        await CloseAsync(earlier, lines, cancellationToken);
    }

    /// <summary>The students sit the paper at its ordinary time.</summary>
    public async Task ReturnAsync(IReadOnlyCollection<ExamEntryCourse> lines, CancellationToken cancellationToken)
    {
        var earlier = lines.Select(l => l.MakeUpSitting).OfType<ExamSitting>().Distinct().ToList();
        foreach (var line in lines)
            (line.MakeUpSitting, line.MakeUpSittingId) = (null, null);
        await CloseAsync(earlier, lines, cancellationToken);
    }

    /// <summary>
    /// Q-35: papers on a make-up day that became a holiday move to the next working day, and their students are told. The Controller sees it as a clash again when a
    /// student has another make-up paper then.
    /// </summary>
    /// <param name="working">The working days as they are now.</param>
    public async Task FollowCalendarAsync(int termId, WorkingDays working, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var hit = (await slots.Query().Include(s => s.ExamEvent).Include(s => s.Sittings).Where(s => s.ExamEvent.AcademicTermId == termId && s.ExamEvent.CancelledAt == null && s.IsMakeUp
            && s.CancelledAt == null && s.ExamDate > today).ToListAsync(cancellationToken)).FindAll(s => !working.IsWorkingDay(s.ExamDate));
        foreach (var slot in hit)
        {
            if (working.Find(slot.ExamDate, 1) is not { } next)
                continue;
            var ids = slot.Sittings.Where(s => s.CancelledAt is null).Select(s => s.Id).ToList();
            var lines = await entries.Query().Include(l => l.ExamEntryForm).ThenInclude(f => f.Student).ThenInclude(s => s.UserAccount).Include(l => l.MakeUpSitting)
                .Where(l => l.MakeUpSittingId != null && ids.Contains(l.MakeUpSittingId.Value) && l.RemovedAt == null && l.ExamEntryForm.CancelledAt == null).ToListAsync(cancellationToken);
            foreach (var paper in lines.GroupBy(l => l.ExamCourseId))
                await PutAsync(slot.ExamEventId, [.. paper], next, new SittingTime(slot.StartTime, slot.EndTime), cancellationToken);
            await TellAsync(slot.ExamEvent, lines, cancellationToken);
        }
    }

    /// <summary>FR-EXM-06: a change of a published routine is told at once.</summary>
    public async Task TellAsync(ExamEvent exam, IReadOnlyCollection<ExamEntryCourse> lines, CancellationToken cancellationToken)
    {
        if (exam.RoutinePublishedAt is null)
            return;
        var key = string.Create(CultureInfo.InvariantCulture, $"ExamRoutine:{exam.Id}:{clock.Now:yyyyMMddHHmmss}");
        foreach (var account in lines.Select(l => l.ExamEntryForm.Student.UserAccount).DistinctBy(a => a.Id))
            await notifications.EnqueueAsync(account, NotificationEventCodes.ExamRoutineChanged, key, new Dictionary<string, string> { ["Examination"] = exam.Name }, cancellationToken: cancellationToken);
    }

    private async Task CloseAsync(List<ExamSitting> earlier, IReadOnlyCollection<ExamEntryCourse> moved, CancellationToken cancellationToken)
    {
        var movedIds = moved.Select(l => l.Id).ToList();
        foreach (var old in earlier)
        {
            var oldId = old.Id;
            if (await entries.Query().AnyAsync(l => l.MakeUpSittingId == oldId && l.RemovedAt == null && !movedIds.Contains(l.Id), cancellationToken))
                continue; // other students still sit it there
            old.CancelledAt = clock.Now;
            var slotId = old.ExamSlotId;
            var slot = await slots.Query().Include(s => s.Sittings).SingleAsync(s => s.Id == slotId, cancellationToken);
            if (slot.Sittings.All(s => s.CancelledAt is not null))
                slot.CancelledAt = clock.Now;
        }
    }
}
