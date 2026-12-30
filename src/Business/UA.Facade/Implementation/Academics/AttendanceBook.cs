using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Faculty;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Framework.Constants;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>The dates of a semester that matter for the attendance.</summary>
internal sealed record AttendanceTerm(AcademicTerm Term, DayRange? Teaching, DateOnly? LockOn, DateOnly? LastRegistrationDay, IReadOnlyList<DayRange> Holidays)
{
    public DateOnly Start => AcademicCalendarRule.Semester(Term.CalendarYear, Term.SemesterNo).Start;

    public string Name => string.Create(CultureInfo.InvariantCulture, $"{Term.CalendarYear}, Semester {Term.SemesterNo}");

    /// <summary>The day of the lock is the last one for entries.</summary>
    public bool IsLockedOn(DateOnly today) => LockOn < today;

    public bool IsHoliday(DateOnly day) => Holidays.Any(h => h.Contains(day));

    /// <summary>The last day on which a class can be: teaching and entries both end.</summary>
    public DateOnly? LastClassDay => Teaching is null ? null : LockOn < Teaching.End ? LockOn : Teaching.End;
}

/// <summary>The attendance of one student in a semester, as stored at the lock or as it is now.</summary>
internal sealed record StudentStanding(
    int RegistrationId, string StudentId, string Name, int SectionId, IReadOnlyList<CourseStanding> Courses, decimal? Average, AttendanceStandingType Standing, decimal Collegiate, decimal DisCollegiate,
    bool IsFixed);

/// <param name="LineId">The current line of the registration.</param>
internal sealed record CourseStanding(int LineId, int OfferingId, string Code, string Title, CourseType Type, AttendanceTally Tally, decimal? Percent, decimal? Marks, int ScaleId);

/// <summary>What recording, showing and fixing the attendance share. It never saves.</summary>
internal sealed class AttendanceBook(
    IRepository<AcademicTerm> terms, IRepository<CalendarEvent> events, IRepository<Registration> registrations, IRepository<RegistrationCourse> lines, IRepository<AttendanceRecord> records,
    IRepository<ExcusedAbsence> excuses, IRepository<AttendanceStanding> standings, IRepository<AttendanceScale> scales, IRepository<MentorAssignment> mentors,
    IRepository<Notification> sent, IConfigurationParameterService parameters, INotificationQueue notifications, IClock clock)
{
    private readonly Dictionary<(int, DateOnly), (decimal Collegiate, decimal DisCollegiate, AttendanceScale Scale)> _settings = [];

    public async Task<AttendanceTerm?> FindTermAsync(int termId, CancellationToken cancellationToken)
    {
        var term = await terms.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == termId && t.PublishedAt != null, cancellationToken);
        if (term is null)
            return null;
        var rows = await events.Query().AsNoTracking().Where(e => e.AcademicTermId == termId && e.CancelledAt == null && (e.EventType == CalendarEventType.Teaching || e.EventType == CalendarEventType.AttendanceLock
            || e.EventType == CalendarEventType.LastRegistrationDay || e.EventType == CalendarEventType.Holiday)).ToListAsync(cancellationToken);
        DayRange? Range(CalendarEventType type) => rows.Where(e => e.EventType == type).Select(e => new DayRange(e.StartDate, e.EndDate)).FirstOrDefault();
        return new AttendanceTerm(term, Range(CalendarEventType.Teaching), Range(CalendarEventType.AttendanceLock)?.End, Range(CalendarEventType.LastRegistrationDay)?.End,
            [.. rows.Where(e => e.EventType == CalendarEventType.Holiday).Select(e => new DayRange(e.StartDate, e.EndDate))]);
    }

    /// <summary>The published semesters, the latest first, with the one to show.</summary>
    public async Task<(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term)> FindTermsAsync(int? termId, CancellationToken cancellationToken)
    {
        List<OfferingTermDto> choices = [.. (await terms.Query().AsNoTracking().Where(t => t.PublishedAt != null).OrderByDescending(t => t.CalendarYear).ThenByDescending(t => t.SemesterNo)
            .ToListAsync(cancellationToken)).Select(t => RoutineService.ToChoice(t, clock.Today))];
        return (choices, choices.Find(t => t.Id == termId) ?? choices.Find(t => t.IsPresent) ?? choices.FirstOrDefault());
    }

    /// <summary>ACA2, open point 2 and FR-ACA-09: until the last registration day everybody whose registration is not cancelled, after it only the confirmed ones.</summary>
    public Expression<Func<RegistrationCourse, bool>> OnClassList(AttendanceTerm term)
    {
        var onlyConfirmed = term.LastRegistrationDay < clock.Today;
        return l => l.RemovedAt == null && l.Registration.Status != RegistrationStatus.Cancelled && (!onlyConfirmed || l.Registration.Status == RegistrationStatus.Confirmed);
    }

    public Expression<Func<Registration, bool>> Counts(AttendanceTerm term)
    {
        var onlyConfirmed = term.LastRegistrationDay < clock.Today;
        return r => r.Status != RegistrationStatus.Cancelled && (!onlyConfirmed || r.Status == RegistrationStatus.Confirmed);
    }

    /// <summary>The attendance of some registrations of a semester: what was fixed at the lock, and otherwise worked out from the classes.</summary>
    /// <param name="which">Which registrations of the semester.</param>
    public async Task<IReadOnlyList<StudentStanding>> ComputeAsync(AttendanceTerm term, IQueryable<Registration> which, CancellationToken cancellationToken)
    {
        var termId = term.Term.Id;
        var rows = await which.Where(r => r.AcademicTermId == termId).OrderBy(r => r.StudentId)
            .Select(r => new { r.Id, r.StudentId, r.Student.NameEnglish, r.SectionId, r.Section.Batch.Program.DepartmentId }).ToListAsync(cancellationToken);
        if (rows.Count == 0)
            return [];
        var ids = rows.Select(r => r.Id).ToList();
        var stored = await standings.Query().AsNoTracking().AsSplitQuery().Include(s => s.Courses).ThenInclude(c => c.RegistrationCourse).ThenInclude(l => l.Offering).ThenInclude(o => o.CurriculumCourse)
            .ThenInclude(c => c.Course).Where(s => ids.Contains(s.RegistrationId)).ToDictionaryAsync(s => s.RegistrationId, cancellationToken);
        var open = ids.Where(id => !stored.ContainsKey(id)).ToList();
        var courses = (await lines.Query().Where(l => open.Contains(l.RegistrationId) && l.RemovedAt == null
                && (l.Offering.CurriculumCourse.CourseType == CourseType.Theory || l.Offering.CurriculumCourse.CourseType == CourseType.Sessional))
            .Select(l => new { l.Id, l.OfferingId, l.RegistrationId, l.Offering.CurriculumCourseId, l.Offering.CurriculumCourse.Course.Code, l.Offering.CurriculumCourse.Title, l.Offering.CurriculumCourse.CourseType })
            .ToListAsync(cancellationToken)).ToLookup(l => l.RegistrationId);
        var excused = (await excuses.Query().Where(e => open.Contains(e.RegistrationId) && e.Status == ExcusedAbsenceStatus.Approved)
            .Select(e => new { e.RegistrationId, e.FromDate, e.ToDate }).ToListAsync(cancellationToken)).ToLookup(e => e.RegistrationId, e => new DayRange(e.FromDate, e.ToDate));
        var tallies = await TallyAsync(open, excused, cancellationToken);

        var result = new List<StudentStanding>();
        foreach (var row in rows)
        {
            if (stored.GetValueOrDefault(row.Id) is { } known)
            {
                result.Add(new StudentStanding(row.Id, row.StudentId, row.NameEnglish, row.SectionId,
                    [.. known.Courses.Select(c => new CourseStanding(c.RegistrationCourseId, c.RegistrationCourse.OfferingId, c.RegistrationCourse.Offering.CurriculumCourse.Course.Code, c.RegistrationCourse.Offering.CurriculumCourse.Title,
                        c.RegistrationCourse.Offering.CurriculumCourse.CourseType, new AttendanceTally(c.ClassesCounted, c.ClassesAttended, c.ClassesExcused), c.AttendancePercent, c.Marks, c.AttendanceScaleId))
                        .OrderBy(c => c.Code, StringComparer.Ordinal)],
                    known.AveragePercent, known.Standing, known.CollegiateThreshold, known.DisCollegiateThreshold, true));
                continue;
            }

            var (collegiate, disCollegiate, scale) = await FindSettingsAsync(row.DepartmentId, term.Start, cancellationToken);
            List<AttendanceBand> bands = [.. scale.Bands.Select(b => new AttendanceBand(b.LowerBound, b.Marks))];
            List<CourseStanding> own =
            [
                .. courses[row.Id].OrderBy(c => c.Code, StringComparer.Ordinal).Select(c =>
                {
                    var tally = tallies.GetValueOrDefault((row.Id, c.CurriculumCourseId)) ?? new AttendanceTally(0, 0, 0);
                    return new CourseStanding(c.Id, c.OfferingId, c.Code, c.Title, c.CourseType, tally, tally.Percent, AttendanceRule.MarksOf(tally.Percent, bands), scale.Id);
                })
            ];
            var average = AttendanceRule.Average(own.Select(c => c.Percent));
            result.Add(new StudentStanding(row.Id, row.StudentId, row.NameEnglish, row.SectionId, own, average, AttendanceRule.StandingOf(average, collegiate, disCollegiate), collegiate, disCollegiate, false));
        }

        return result;
    }

    /// <summary>
    /// The classes per registration and course. Through the course and not the line: after a section change the classes of the old section count for the same course (ACA2, open
    /// point 13). The database counts; only for students with excused days the days are read.
    /// </summary>
    private async Task<Dictionary<(int RegistrationId, int CourseId), AttendanceTally>> TallyAsync(List<int> ids, ILookup<int, DayRange> excused, CancellationToken cancellationToken)
    {
        var held = records.Query().Where(r => ids.Contains(r.RegistrationCourse.RegistrationId) && r.ClassSession.Status == ClassStatus.Held);
        var withDays = excused.Select(g => g.Key).ToList();
        var counts = await held.Where(r => !withDays.Contains(r.RegistrationCourse.RegistrationId))
            .GroupBy(r => new { r.RegistrationCourse.RegistrationId, r.RegistrationCourse.Offering.CurriculumCourseId })
            .Select(g => new { g.Key, All = g.Count(), Absent = g.Count(r => r.Status == AttendanceStatus.Absent) }).ToListAsync(cancellationToken);
        var result = counts.ToDictionary(c => (c.Key.RegistrationId, c.Key.CurriculumCourseId), c => new AttendanceTally(c.All, c.All - c.Absent, 0));
        if (withDays.Count == 0)
            return result;
        var rows = await held.Where(r => withDays.Contains(r.RegistrationCourse.RegistrationId))
            .Select(r => new { r.RegistrationCourse.RegistrationId, r.RegistrationCourse.Offering.CurriculumCourseId, r.ClassSession.ClassDate, r.Status }).ToListAsync(cancellationToken);
        foreach (var group in rows.GroupBy(r => (r.RegistrationId, r.CurriculumCourseId)))
            result[group.Key] = AttendanceRule.Tally(group.Select(r => (r.ClassDate, r.Status)), [.. excused[group.Key.RegistrationId]]);
        return result;
    }

    /// <summary>BR-11, BR-12: the percentages and the scale that hold for a department in a semester.</summary>
    public async Task<(decimal Collegiate, decimal DisCollegiate, AttendanceScale Scale)> FindSettingsAsync(int departmentId, DateOnly start, CancellationToken cancellationToken)
    {
        if (_settings.TryGetValue((departmentId, start), out var known))
            return known;
        var versions = await scales.Query().AsNoTracking().Include(s => s.Bands).Where(s => s.DepartmentId == departmentId).ToListAsync(cancellationToken);
        return _settings[(departmentId, start)] = (await parameters.GetDecimalAsync(ParameterCodes.CollegiateThreshold, departmentId, start, cancellationToken),
            await parameters.GetDecimalAsync(ParameterCodes.DisCollegiateThreshold, departmentId, start, cancellationToken),
            versions.Where(v => v.IsCurrent && v.EffectiveFrom <= start).MaxBy(v => v.EffectiveFrom)
                ?? throw new InvalidOperationException($"Department {departmentId} has no attendance scale on {start:yyyy-MM-dd}."));
    }

    /// <summary>
    /// FR-ACA-18: tells the student and the mentor when the standing got worse. Messages start after the last registration day; whoever is below the limit then and heard nothing
    /// is told with the next class (ACA2, open point 9).
    /// </summary>
    /// <param name="before">The standings before the change; empty when only the present ones matter.</param>
    public async Task TellAsync(AttendanceTerm term, IReadOnlyList<StudentStanding> before, IReadOnlyList<StudentStanding> after, CancellationToken cancellationToken)
    {
        if (term.LastRegistrationDay is not { } last || clock.Today <= last)
            return;
        var earlier = before.ToDictionary(s => s.RegistrationId, s => s.Standing);
        foreach (var student in after.Where(s => s.Standing is AttendanceStandingType.NonCollegiate or AttendanceStandingType.DisCollegiate))
        {
            var prefix = string.Create(CultureInfo.InvariantCulture, $"Standing:{student.RegistrationId}:{student.Standing}:");
            if ((!earlier.TryGetValue(student.RegistrationId, out var old) || old == student.Standing)
                && await sent.Query().AnyAsync(n => n.EventKey.StartsWith(prefix), cancellationToken))
                continue;
            var (id, sectionId) = (student.StudentId, student.SectionId);
            var people = await registrations.Query().Where(r => r.Id == student.RegistrationId).Select(r => r.Student.UserAccount).ToListAsync(cancellationToken);
            people.AddRange(await mentors.Query().Where(m => m.SectionId == sectionId && m.EndedAt == null).Select(m => m.Faculty.Employee.UserAccount).ToListAsync(cancellationToken));
            foreach (var account in people.OfType<UserAccount>())
                await notifications.EnqueueAsync(account, student.Standing == AttendanceStandingType.NonCollegiate ? NotificationEventCodes.AttendanceNonCollegiate : NotificationEventCodes.AttendanceDisCollegiate,
                    prefix + clock.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture), new Dictionary<string, string> { ["StudentId"] = id }, cancellationToken: cancellationToken);
        }
    }

    public static StudentAttendanceDto ToDto(StudentStanding student, string section) => new(
        student.RegistrationId, student.StudentId, student.Name, section,
        [.. student.Courses.Select(c => new CourseAttendanceDto(c.OfferingId, c.Code, c.Title, c.Type.ToString(), c.Tally.Counted, c.Tally.Attended, c.Tally.Excused, c.Percent, c.Marks))], student.Average,
        student.Standing.ToString());
}
