using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Students;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Academics;

/// <summary>FR-ACA-11: the published week of the signed-in person. A student sees the section of the registration, a teacher the own classes.</summary>
internal sealed class MyRoutineService(
    IRepository<Student> students, IRepository<FacultyMember> teachers, IRepository<Registration> registrations, IRepository<ClassRoutine> routines, IRepository<AcademicTerm> terms,
    IRepository<CalendarEvent> events, IRepository<ClassSession> classes,
    RoutineBook book, ICurrentUser currentUser, IClock clock) : IMyRoutineService
{
    public async Task<MyRoutineDto?> GetAsync(int? termId, CancellationToken cancellationToken = default)
    {
        if (await FindMineAsync(cancellationToken) is not { } mine)
            return null;
        var termIds = mine.Select(s => s.AcademicTermId).Distinct().ToList();
        List<OfferingTermDto> choices = [.. (await terms.Query().AsNoTracking().Where(t => termIds.Contains(t.Id)).OrderByDescending(t => t.CalendarYear).ThenByDescending(t => t.SemesterNo)
            .ToListAsync(cancellationToken)).Select(t => RoutineService.ToChoice(t, clock.Today))];
        var term = choices.Find(t => t.Id == termId) ?? choices.Find(t => t.IsPresent) ?? choices.FirstOrDefault();
        if (term is null)
            return new MyRoutineDto([], null, [], []);
        var teaching = await book.FindTeachingAsync(term.Id, cancellationToken);
        var day = teaching is null || clock.Today <= teaching.End ? clock.Today : teaching.End;
        var inTerm = mine.Where(s => s.AcademicTermId == term.Id).ToList();
        return new MyRoutineDto(choices, term, RoutineBook.ToWeek(inTerm.Where(s => s.EffectiveTo is null || s.EffectiveTo >= day)),
            [.. (await FindChangesAsync(inTerm, cancellationToken)).Where(c => c.Status is ClassStatus.Planned or ClassStatus.Cancelled).Select(c => new ClassChangeDto(c.ClassDate, c.StartTime, c.EndTime,
                c.Offering.CurriculumCourse.Course.Code, c.Offering.CurriculumCourse.Title, RoutineBook.NameOf(c.Offering.Section), c.Faculty.Employee.NameEnglish, RoutineBook.NameOf(c.Room),
                c.Status == ClassStatus.Cancelled, c.CancellationReason))]);
    }

    public async Task<MyDayDto?> FindDayAsync(CancellationToken cancellationToken = default)
    {
        var today = clock.Today;
        if (await FindMineAsync(cancellationToken) is not { Count: > 0 } mine)
            return null;
        var termIds = mine.Select(s => s.AcademicTermId).Distinct().ToList();
        var rows = await events.Query().AsNoTracking().Where(e => termIds.Contains(e.AcademicTermId) && e.EndDate >= today && e.CancelledAt == null
            && (e.EventType == CalendarEventType.Teaching || e.EventType == CalendarEventType.Holiday)).ToListAsync(cancellationToken);
        var teaching = rows.Where(e => e.EventType == CalendarEventType.Teaching).OrderBy(e => e.StartDate).ToList();
        if (teaching.Count == 0)
            return null;

        var changes = await FindChangesAsync(mine, cancellationToken);
        var cancelled = changes.Where(c => c is { Status: ClassStatus.Cancelled, RoutineSlotId: not null }).Select(c => (c.RoutineSlotId!.Value, c.ClassDate)).ToHashSet();
        IReadOnlyList<RoutineSlotDto> ClassesOn(DateOnly day) =>
        [
            .. RoutineBook.ToWeek(On(day).Where(s => !cancelled.Contains((s.Id, day)))).Concat(changes.Where(c => c.RoutineSlotId is null && c.ClassDate == day && c.Status != ClassStatus.Cancelled)
                .Select(RoutineBook.ToDto)).OrderBy(s => s.Start)
        ];

        List<RoutineSlot> On(DateOnly day) => rows.Exists(e => e.EventType == CalendarEventType.Holiday && e.StartDate <= day && e.EndDate >= day) ? []
            : [.. mine.Where(s => s.DayOfWeek == day.DayOfWeek && s.EffectiveFrom <= day && (s.EffectiveTo is null || s.EffectiveTo >= day)
                && teaching.Exists(t => t.AcademicTermId == s.AcademicTermId && t.StartDate <= day && t.EndDate >= day))];

        for (var day = today.AddDays(1); day <= teaching[^1].EndDate; day = day.AddDays(1))
            if (ClassesOn(day) is { Count: > 0 } next)
                return new MyDayDto(ClassesOn(today), day, next[0]);
        return ClassesOn(today) is { Count: > 0 } last ? new MyDayDto(last, null, null) : null;
    }

    /// <summary>The recorded, cancelled and make-up classes from today on, of the courses in these weekly classes.</summary>
    private async Task<List<ClassSession>> FindChangesAsync(IReadOnlyCollection<RoutineSlot> mine, CancellationToken cancellationToken)
    {
        var facultyId = await FindTeacherIdAsync(cancellationToken); // of a shared course each teacher sees only the own make-up classes
        var (today, offeringIds, slotIds) = (clock.Today, mine.Select(s => s.OfferingId).Distinct().ToList(), mine.Select(s => (int?)s.Id).ToList());
        return await classes.Query().AsNoTracking().Include(c => c.Offering).ThenInclude(o => o.CurriculumCourse).ThenInclude(c => c.Course)
            .Include(c => c.Offering).ThenInclude(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program).Include(c => c.Faculty).ThenInclude(f => f.Employee).Include(c => c.Room)
            .Where(c => c.ClassDate >= today && (facultyId == null ? offeringIds.Contains(c.OfferingId) : c.FacultyId == facultyId || slotIds.Contains(c.RoutineSlotId))).OrderBy(c => c.ClassDate).ThenBy(c => c.StartTime).ToListAsync(cancellationToken);
    }

    private async Task<int?> FindTeacherIdAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        return await teachers.Query().Where(t => t.Employee.UserAccountId == userId).Select(t => (int?)t.Id).SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>The published weekly classes of all semesters; null for an account without a student or teacher.</summary>
    private async Task<List<RoutineSlot>?> FindMineAsync(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return null;
        var student = await students.Query().Where(s => s.UserAccountId == userId).Select(s => new { s.StudentId, s.SectionId }).SingleOrDefaultAsync(cancellationToken);
        var facultyId = await FindTeacherIdAsync(cancellationToken);
        if (student is null && facultyId is null)
            return null;

        var ids = new HashSet<int>(); // the routines the person belongs to
        if (student is not null)
        {
            var registered = await registrations.Query().Where(r => r.StudentId == student.StudentId && r.Status != RegistrationStatus.Cancelled)
                .Select(r => new { r.AcademicTermId, r.SectionId }).ToListAsync(cancellationToken);
            var inTerms = registered.ToDictionary(r => r.AcademicTermId, r => r.SectionId);
            var sectionIds = registered.Select(r => r.SectionId).Append(student.SectionId).Distinct().ToList();
            foreach (var routine in await routines.Query().Where(r => r.PublishedAt != null && sectionIds.Contains(r.SectionId)).Select(r => new { r.Id, r.AcademicTermId, r.SectionId }).ToListAsync(cancellationToken))
                if (inTerms.GetValueOrDefault(routine.AcademicTermId, student.SectionId) == routine.SectionId)
                    ids.Add(routine.Id);
        }

        var list = ids.ToList();
        return await book.Whole().AsNoTracking().Where(s => s.ClassRoutine.PublishedAt != null && (list.Contains(s.ClassRoutineId) || s.FacultyId == facultyId)).ToListAsync(cancellationToken);
    }
}
