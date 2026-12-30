using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Students;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>A paper with everything that the routine shows of it.</summary>
/// <param name="Sitting">Where it is sat now, or null.</param>
/// <param name="DepartmentIds">Of the batches that take the course and of the committee.</param>
/// <param name="OfferingIds">The offerings whose students and teachers it concerns.</param>
internal sealed record RoutinePaper(PaperToPlan Plan, ExamCourse Course, ExamSitting? Sitting, IReadOnlyList<string> Batches, HashSet<int> DepartmentIds, IReadOnlyList<int> OfferingIds)
{
    public PlannedPaper? Place => Sitting is null ? null : new PlannedPaper(Plan.Id, Sitting.ExamSlot.ExamDate, new SittingTime(Sitting.ExamSlot.StartTime, Sitting.ExamSlot.EndTime));
}

/// <param name="Period">Null while the calendar has none.</param>
/// <param name="Days">The days of the period on which examinations can be.</param>
internal sealed record RoutineSituation(IReadOnlyList<RoutinePaper> Papers, DayRange? Period, IReadOnlyList<DateOnly> Days, int Rooms, int Seats)
{
    public IReadOnlyDictionary<int, PaperToPlan> ById { get; } = Papers.ToDictionary(p => p.Plan.Id, p => p.Plan);

    public IReadOnlyList<PlannedPaper> Placed { get; } = [.. Papers.Select(p => p.Place).OfType<PlannedPaper>()];
}

/// <summary>What preparing and showing the routine of an examination share (FR-EXM-06). It never saves.</summary>
internal sealed class ExamRoutineBook(
    IRepository<ExamCourse> courses, IRepository<ExamSlot> slots, IRepository<ExamSitting> sittings, IRepository<Offering> offerings, IRepository<RegistrationCourse> lines, IRepository<Room> rooms,
    IRepository<CalendarEvent> calendar, IRepository<WeeklyHoliday> weeklyHolidays, IRepository<Student> students, INotificationQueue notifications, IClock clock)
{
    /// <summary>The written papers with their students, and the days and seats there are for them.</summary>
    /// <param name="exam">The examination.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    public async Task<RoutineSituation> LoadAsync(ExamEvent exam, CancellationToken cancellationToken)
    {
        var (eventId, termId) = (exam.Id, exam.AcademicTermId);
        // A sessional course is examined in its laboratory and by a viva, so it has no paper here.
        var examined = await courses.Query().AsSplitQuery().Include(c => c.CurriculumCourse).ThenInclude(c => c.Course).Include(c => c.ExamCommittee).ThenInclude(c => c.Batch).ThenInclude(b => b.Program)
            .Include(c => c.Sittings.Where(s => s.CancelledAt == null)).ThenInclude(s => s.ExamSlot).Include(c => c.Entries.Where(e => e.RemovedAt == null)).ThenInclude(e => e.ExamEntryForm)
            .Where(c => c.ExamEventId == eventId && c.CancelledAt == null && c.MarkSchemeVersion.Components.Any(m => m.ComponentType == MarkComponentType.SemesterFinal)).ToListAsync(cancellationToken);
        var courseIds = examined.Select(c => c.CurriculumCourseId).ToHashSet();
        var given = (await offerings.Query().AsNoTracking().Include(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .Where(o => o.AcademicTermId == termId && o.Status == OfferingStatus.Active && courseIds.Contains(o.CurriculumCourseId)).ToListAsync(cancellationToken)).ToLookup(o => o.CurriculumCourseId);
        var registered = (await lines.Query().Where(l => l.RemovedAt == null && l.Registration.AcademicTermId == termId && l.Registration.Status == RegistrationStatus.Confirmed
                && courseIds.Contains(l.Offering.CurriculumCourseId)).Select(l => new { l.Offering.CurriculumCourseId, l.Registration.StudentId }).ToListAsync(cancellationToken))
            .ToLookup(l => l.CurriculumCourseId, l => l.StudentId);
        var halls = await rooms.Query().AsNoTracking().Where(r => r.IsActive && r.SeatRows > 0 && r.SeatColumns > 0).Select(r => new { r.SeatRows, r.SeatColumns, r.Capacity }).ToListAsync(cancellationToken);
        var dates = await calendar.Query().AsNoTracking().Where(d => d.AcademicTermId == termId && d.CancelledAt == null).ToListAsync(cancellationToken);
        var weekly = await weeklyHolidays.Query().AsNoTracking().ToListAsync(cancellationToken);

        var type = ExamEventRule.DatesOf(exam.EventType).Days;
        var period = dates.Where(d => d.EventType == type).Select(d => new DayRange(d.StartDate, d.EndDate)).FirstOrDefault();
        var working = new WorkingDays([.. weekly.Select(w => new WeeklyHolidayRange(w.DayOfWeek, w.EffectiveFrom, w.EffectiveTo))],
            [.. dates.Where(d => d.EventType == CalendarEventType.Holiday).Select(d => new DayRange(d.StartDate, d.EndDate))]);
        return new RoutineSituation(
            [
                .. examined.OrderBy(c => c.CurriculumCourse.Course.Code, StringComparer.Ordinal).ThenBy(c => c.Id).Select(c =>
                {
                    // Only retake and improvement students sit the separate paper of an old course (FR-EXM-21).
                    List<Offering> own = c.IsSeparatePaper ? [] : [.. given[c.CurriculumCourseId]];
                    List<Batch> batches = [.. own.Select(o => o.Section.Batch).DistinctBy(b => b.Id).OrderBy(b => b.Program.Code, StringComparer.Ordinal).ThenByDescending(b => b.AdmissionYear)];
                    HashSet<string> sits = [.. c.IsSeparatePaper ? [] : registered[c.CurriculumCourseId], .. c.Entries.Where(e => e.RemovedAt is null && e.ExamEntryForm.CancelledAt is null).Select(e => e.ExamEntryForm.StudentId)];
                    return new RoutinePaper(new PaperToPlan(c.Id, [.. batches.Select(b => b.Id)], c.CurriculumCourse.Course.Code, sits), c, c.Sittings.SingleOrDefault(s => s.CancelledAt is null && !s.IsMakeUp),
                        [.. batches.Select(b => FormattableString.Invariant($"{b.Program.Code} {b.AdmissionYear}"))], [c.ExamCommittee.Batch.Program.DepartmentId, .. batches.Select(b => b.Program.DepartmentId)],
                        [.. own.Select(o => o.Id)]);
                })
            ], period, period is null ? [] : ExamRoutineRule.DaysOf(period, day => !working.IsWorkingDay(day)), halls.Count, halls.Sum(h => ExamRoutineRule.SeatsOf(h.SeatRows!.Value, h.SeatColumns!.Value, h.Capacity)));
    }

    /// <summary>
    /// Takes papers off their present sittings. The rows stay (BR-42). The caller saves before <see cref="PlaceAsync"/>, because a paper has one ordinary sitting at a time.
    /// </summary>
    public void TakeOff(IEnumerable<RoutinePaper> papers)
    {
        foreach (var paper in papers)
            paper.Sitting?.CancelledAt = clock.Now;
    }

    /// <summary>Puts papers into slots, and closes the slots that nobody needs any more.</summary>
    public async Task PlaceAsync(ExamEvent exam, IReadOnlyCollection<PlannedPaper> places, CancellationToken cancellationToken)
    {
        var eventId = exam.Id;
        var open = await slots.Query().Include(s => s.Sittings).Where(s => s.ExamEventId == eventId && s.CancelledAt == null && !s.IsMakeUp).ToListAsync(cancellationToken);
        var used = new HashSet<ExamSlot>();
        foreach (var place in places)
        {
            var slot = open.Find(s => s.ExamDate == place.Date && s.StartTime == place.Time.Start && s.EndTime == place.Time.End);
            if (slot is null)
            {
                slot = new ExamSlot { ExamEventId = eventId, ExamDate = place.Date, StartTime = place.Time.Start, EndTime = place.Time.End };
                await slots.AddAsync(slot, cancellationToken);
                open.Add(slot);
            }

            used.Add(slot);
            await sittings.AddAsync(new ExamSitting { ExamSlot = slot, ExamCourseId = place.PaperId, ExamEventId = eventId }, cancellationToken);
        }

        foreach (var empty in open.Where(s => !used.Contains(s) && s.Sittings.All(p => p.CancelledAt is not null)))
            empty.CancelledAt = clock.Now;
    }

    /// <summary>The students who sit these papers and the teachers of their courses.</summary>
    /// <param name="exam">The examination.</param>
    /// <param name="papers">The papers that the message is about.</param>
    /// <param name="code">The event.</param>
    /// <param name="key">Once per person and key.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    public Task TellAsync(ExamEvent exam, IReadOnlyCollection<RoutinePaper> papers, string code, string key, CancellationToken cancellationToken) =>
        TellAsync(exam, papers.SelectMany(p => p.Plan.Students).ToHashSet(), papers.SelectMany(p => p.OfferingIds).ToHashSet(), code, key, cancellationToken);

    /// <summary>
    /// A paper leaves the examination: its sitting goes with it. When the routine is published, everybody who had registered for the course and its teachers are told.
    /// The empty slot closes with the next change of the routine.
    /// </summary>
    /// <param name="exam">The examination.</param>
    /// <param name="course">With its sittings.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    public async Task DropAsync(ExamEvent exam, ExamCourse course, CancellationToken cancellationToken)
    {
        if (course.Sittings.SingleOrDefault(s => s.CancelledAt is null && !s.IsMakeUp) is not { } sitting)
            return;
        sitting.CancelledAt = clock.Now;
        if (exam.RoutinePublishedAt is null)
            return;
        var (courseId, termId) = (course.CurriculumCourseId, exam.AcademicTermId);
        var own = await offerings.Query().Where(o => o.AcademicTermId == termId && o.CurriculumCourseId == courseId).Select(o => o.Id).ToListAsync(cancellationToken);
        var studentIds = await lines.Query().Where(l => own.Contains(l.OfferingId)).Select(l => l.Registration.StudentId).Distinct().ToListAsync(cancellationToken);
        await TellAsync(exam, [.. studentIds], [.. own], NotificationEventCodes.ExamRoutineChanged, FormattableString.Invariant($"ExamRoutine:{exam.Id}:{course.Id}:gone"), cancellationToken);
    }

    private async Task TellAsync(ExamEvent exam, HashSet<string> studentIds, HashSet<int> offeringIds, string code, string key, CancellationToken cancellationToken)
    {
        List<UserAccount> accounts = await students.Query().Where(s => studentIds.Contains(s.StudentId)).Select(s => s.UserAccount).ToListAsync(cancellationToken);
        accounts.AddRange(await offerings.Query().Where(o => offeringIds.Contains(o.Id)).SelectMany(o => o.Teachers.Where(t => t.EndedAt == null).Select(t => t.Faculty.Employee.UserAccount)).ToListAsync(cancellationToken));
        var values = new Dictionary<string, string> { ["Examination"] = exam.Name };
        foreach (var account in accounts.DistinctBy(a => a.Id))
            await notifications.EnqueueAsync(account, code, key, values, cancellationToken: cancellationToken);
    }

    /// <summary>When the papers of these examinations are sat, once the routine is published. The key is the course of the examination.</summary>
    public async Task<IReadOnlyDictionary<int, (DateOnly Date, ExamTimeDto Time)>> FindPublishedAsync(IReadOnlyCollection<int> eventIds, CancellationToken cancellationToken) =>
        (await sittings.Query().Where(s => eventIds.Contains(s.ExamEventId) && s.CancelledAt == null && !s.IsMakeUp && s.ExamCourse.CancelledAt == null && s.ExamSlot.ExamEvent.RoutinePublishedAt != null)
            .Select(s => new { s.ExamCourseId, s.ExamSlot.ExamDate, s.ExamSlot.StartTime, s.ExamSlot.EndTime }).ToListAsync(cancellationToken))
        .ToDictionary(s => s.ExamCourseId, s => (s.ExamDate, new ExamTimeDto(s.StartTime, s.EndTime)));
}
