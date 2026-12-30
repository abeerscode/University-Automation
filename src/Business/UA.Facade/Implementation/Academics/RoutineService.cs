using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Faculty;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Academics;

/// <summary>FR-ACA-11. Every change also writes the routine, whose RowVersion finds a second person who changes it at the same moment (SR-12).</summary>
internal sealed class RoutineService(
    IRepository<ClassRoutine> routines, IRepository<RoutineSlot> slots, IRepository<AcademicTerm> terms, IRepository<Section> sections, IRepository<Offering> offerings,
    IRepository<Room> rooms, IRepository<ClassPeriodSet> periodSets, IRepository<WeeklyHoliday> weeklyHolidays, IRepository<FacultyMember> teachers, RoutineBook book, Exporter exporter, IAccessService access,
    ICurrentUser currentUser, IClock clock, IUnitOfWork unitOfWork) : IRoutineService
{
    private const string BySection = "Section", ByTeacher = "Teacher", ByRoom = "Room";

    public async Task<RoutineListDto> ListAsync(int? termId, int? departmentId, int pageNumber, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.RoutineManage, cancellationToken);
        var (choices, term) = await FindTermsAsync(termId, cancellationToken);
        if (term is null)
            return new RoutineListDto(choices, null, new PagedResult<SectionRoutineDto>([], 1, ListPaging.PageSize, 0));

        var (id, own, today) = (term.Id, scope.DepartmentIds.ToList(), clock.Today);
        var rows = await offerings.Query().Where(o => o.AcademicTermId == id && o.Status == OfferingStatus.Active
                && (o.CurriculumCourse.CourseType == CourseType.Theory || o.CurriculumCourse.CourseType == CourseType.Sessional)
                && (scope.IsUniversityWide || own.Contains(o.Section.Batch.Program.DepartmentId)) && (departmentId == null || o.Section.Batch.Program.DepartmentId == departmentId))
            .Select(o => new
            {
                o.SectionId, o.Section.Batch.Program.Code, o.Section.Batch.AdmissionYear, o.Section.Name,
                Slots = slots.Query().Count(s => s.OfferingId == o.Id && s.CancelledAt == null && (s.EffectiveTo == null || s.EffectiveTo >= today))
            }).ToListAsync(cancellationToken);
        var published = await routines.Query().Where(r => r.AcademicTermId == id).ToDictionaryAsync(r => r.SectionId, r => r.PublishedAt, cancellationToken);
        List<SectionRoutineDto> all =
        [
            .. rows.GroupBy(r => (r.SectionId, r.Code, r.AdmissionYear, r.Name)).Select(g => new SectionRoutineDto(g.Key.SectionId, g.Key.Code, g.Key.AdmissionYear, g.Key.Name,
                    !published.TryGetValue(g.Key.SectionId, out var at) ? "None" : at is null ? "Draft" : "Published", g.Sum(r => r.Slots), g.Count(r => r.Slots == 0), at))
                .OrderBy(s => s.ProgramCode, StringComparer.Ordinal).ThenByDescending(s => s.AdmissionYear).ThenBy(s => s.SectionName, StringComparer.Ordinal)
        ];
        var page = ListPaging.PageFor(pageNumber, all.Count);
        return new RoutineListDto(choices, term, new PagedResult<SectionRoutineDto>([.. all.Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)], page, ListPaging.PageSize, all.Count));
    }

    public async Task<SectionRoutineDetailsDto> GetAsync(int termId, int sectionId, CancellationToken cancellationToken = default) =>
        await ToDetailsAsync(await LoadAsync(termId, sectionId, Permissions.RoutineManage, cancellationToken), cancellationToken);

    public async Task<RoutineSlotFormDto> GetFormAsync(int termId, int sectionId, int? offeringId, int? slotId, CancellationToken cancellationToken = default)
    {
        var plan = await LoadAsync(termId, sectionId, Permissions.RoutineManage, cancellationToken);
        var teaching = RequireOpen(plan);
        var slot = slotId is { } id ? FindSlot(plan, id) : null;
        var offering = await FindOfferingAsync(plan, slot?.OfferingId ?? offeringId ?? 0, cancellationToken);
        var details = await ToDetailsAsync(plan, cancellationToken);
        var periods = await FindPeriodsAsync(plan, offering, cancellationToken);
        return new RoutineSlotFormDto(details, details.Courses.Single(c => c.OfferingId == offering.Id),
            [.. offering.Teachers.OrderBy(t => t.AssignedAt).Select(t => new OptionDto(t.FacultyId, t.Faculty.Employee.NameEnglish))],
            [.. (await rooms.Query().AsNoTracking().Where(r => r.IsActive).OrderBy(r => r.Building).ThenBy(r => r.Name).ToListAsync(cancellationToken))
                .Select(r => new RoomChoiceDto(r.Id, RoutineBook.NameOf(r), r.RoomType.ToString(), r.Capacity))],
            [.. periods.Select(p => new OptionDto(p.Id, string.Create(CultureInfo.InvariantCulture, $"{p.StartTime:h:mm tt} to {p.EndTime:h:mm tt}")))],
            await FindEarliestAsync(slot, teaching, cancellationToken), plan.Routine?.PublishedAt is not null,
            slot is null ? null : new RoutineSlotValues(slot.FacultyId, slot.RoomId, slot.DayOfWeek, slot.FirstPeriodId, slot.LastPeriodId, null));
    }

    public async Task<IReadOnlyList<string>> SaveSlotAsync(SaveRoutineSlotRequest request, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> clashes = [];
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var plan = await LoadAsync(request.TermId, request.SectionId, Permissions.RoutineManage, cancellationToken);
            var teaching = RequireOpen(plan);
            RequireVersion(plan, request.RowVersion);
            var old = request.SlotId is { } id ? FindSlot(plan, id) : null;
            var offering = await FindOfferingAsync(plan, old?.OfferingId ?? request.OfferingId, cancellationToken);
            var slot = await BuildAsync(plan, offering, request.Values, teaching, old, cancellationToken);
            if (old is not null && (old.FacultyId, old.RoomId, old.DayOfWeek, old.FirstPeriodId, old.LastPeriodId) == (slot.FacultyId, slot.RoomId, slot.DayOfWeek, slot.FirstPeriodId, slot.LastPeriodId))
                throw Refuse("This is the present class. Change the day, the time, the room or the teacher, or go back.");

            // The class that is replaced does not clash with its successor.
            slot.Id = old?.Id ?? 0;
            clashes = await book.FindClashesAsync([slot], request.TermId, teaching, cancellationToken);
            slot.Id = 0;
            if (clashes.Except(request.AcceptedClashes).Any())
                return;
            clashes = [];

            var routine = plan.Routine;
            if (routine is null)
            {
                routine = new ClassRoutine { AcademicTermId = request.TermId, SectionId = request.SectionId };
                await routines.AddAsync(routine, cancellationToken);
            }
            else
            {
                routines.Update(routine);
            }

            var oldTeacher = old?.FacultyId;
            if (old is not null && routine.PublishedAt is null && await book.FindLastHeldAsync(old.Id, cancellationToken) is null)
            {
                (old.FacultyId, old.RoomId, old.DayOfWeek, old.FirstPeriodId, old.LastPeriodId) = (slot.FacultyId, slot.RoomId, slot.DayOfWeek, slot.FirstPeriodId, slot.LastPeriodId);
                return; // nobody has seen the draft
            }

            if (old is not null)
                book.End(old, slot.EffectiveFrom);
            await slots.AddAsync(new RoutineSlot
            {
                ClassRoutine = routine, AcademicTermId = request.TermId, OfferingId = offering.Id, FacultyId = slot.FacultyId, RoomId = slot.RoomId, DayOfWeek = slot.DayOfWeek,
                FirstPeriodId = slot.FirstPeriodId, LastPeriodId = slot.LastPeriodId, EffectiveFrom = slot.EffectiveFrom, EffectiveTo = slot.EffectiveTo
            }, cancellationToken);
            await book.TellChangeAsync(routine, [slot.FacultyId, oldTeacher ?? slot.FacultyId], cancellationToken);
        }, cancellationToken);
        return clashes;
    }

    public Task EndSlotAsync(int slotId, string rowVersion, DateOnly? from, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var at = await slots.Query().Where(s => s.Id == slotId).Select(s => new { s.AcademicTermId, s.ClassRoutine.SectionId }).SingleOrDefaultAsync(cancellationToken) ?? throw SlotNotFound();
        var plan = await LoadAsync(at.AcademicTermId, at.SectionId, Permissions.RoutineManage, cancellationToken);
        var teaching = RequireOpen(plan);
        RequireVersion(plan, rowVersion);
        var slot = FindSlot(plan, slotId);
        var start = plan.Routine!.PublishedAt is null && from is null ? await FindEarliestAsync(slot, teaching, cancellationToken) : from ?? await FindEarliestAsync(slot, teaching, cancellationToken);
        if (RoutineRule.FindStartProblem(start, clock.Today, teaching, await book.FindLastHeldAsync(slotId, cancellationToken)) is { } problem)
            throw Refuse(problem);
        if (plan.Routine.PublishedAt is null && await book.FindLastHeldAsync(slotId, cancellationToken) is null)
            slot.CancelledAt = clock.Now; // nobody has seen the draft, so the class never was
        else
            book.End(slot, start);
        await book.ChangeAsync(plan.Routine, [slot.FacultyId], cancellationToken);
    }, cancellationToken);

    public async Task<IReadOnlyList<string>> PublishAsync(int termId, int sectionId, string rowVersion, IReadOnlyCollection<string> acceptedClashes, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> clashes = [];
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var plan = await LoadAsync(termId, sectionId, Permissions.RoutineManage, cancellationToken);
            var teaching = RequireOpen(plan);
            RequireVersion(plan, rowVersion);
            if (plan.Routine is null || plan.Slots.Count == 0)
                throw Refuse("The routine has no class yet. Add the classes first.");
            if (plan.Routine.PublishedAt is not null)
                throw Refuse("This routine is published already. A change is shown to the students at once.");
            clashes = await book.FindClashesAsync(plan.Slots, termId, teaching, cancellationToken);
            if (clashes.Except(acceptedClashes).Any())
                return;
            clashes = [];
            (plan.Routine.PublishedAt, plan.Routine.PublishedBy) = (clock.Now, currentUser.UserId);
            await book.TellAsync(plan.Routine, NotificationEventCodes.RoutinePublished, string.Create(CultureInfo.InvariantCulture, $"Routine:{plan.Routine.Id}"),
                [.. plan.Slots.Select(s => s.FacultyId).Distinct()], cancellationToken);
        }, cancellationToken);
        return clashes;
    }

    public async Task<WeekDto> GetWeekAsync(WeekRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.RoutineView, cancellationToken);
        var (choices, term) = await FindTermsAsync(request.TermId, cancellationToken);
        var userId = currentUser.UserId;
        var teacher = scope.Roles.Contains(Roles.Teacher)
            ? await teachers.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Employee.UserAccountId == userId, cancellationToken) : null;
        // FR-FAC-02: a part-time or guest teacher sees only the own classes.
        var isLimited = teacher is not null && TeacherAccess.IsLimited(teacher.FacultyType) && !scope.IsUniversityWide && scope.DepartmentIds.Count == 0;
        var ownId = isLimited || (request.By is null && teacher is not null) ? teacher!.Id : (int?)null;
        var by = ownId is not null ? ByTeacher : request.By is ByTeacher or ByRoom ? request.By : BySection;
        var export = await access.FindScopeAsync(Permissions.RoutineExport, cancellationToken);
        if (term is null)
            return new WeekDto(choices, null, by, [], null, [], false);

        var teaching = await book.FindTeachingAsync(term.Id, cancellationToken);
        var day = teaching is null || clock.Today <= teaching.End ? clock.Today : teaching.End; // an ended semester shows its last week
        var id = term.Id;
        var all = await book.Whole().AsNoTracking().Where(s => s.AcademicTermId == id && s.ClassRoutine.PublishedAt != null && (s.EffectiveTo == null || s.EffectiveTo >= day)).ToListAsync(cancellationToken);
        // A teacher, who belongs to no department by role, sees every published routine; a department role of another department only the week of an own
        // teacher and the use of the rooms (ACA2, permissions).
        var seesAll = scope.IsUniversityWide || (teacher is not null && !isLimited);
        List<OptionDto> options = by switch
        {
            _ when isLimited => [.. all.Where(s => s.FacultyId == ownId).Select(s => new OptionDto(s.FacultyId, s.Faculty.Employee.NameEnglish))],
            ByTeacher => [.. all.Where(s => seesAll || scope.Covers(s.Faculty.DepartmentId) || Covers(scope, s)).Select(s => new OptionDto(s.FacultyId, s.Faculty.Employee.NameEnglish))],
            ByRoom => [.. all.Select(s => new OptionDto(s.RoomId, RoutineBook.NameOf(s.Room)))],
            _ => [.. all.Where(s => seesAll || Covers(scope, s)).Select(s => new OptionDto(s.ClassRoutine.SectionId, RoutineBook.NameOf(s.ClassRoutine.Section)))]
        };
        options = [.. options.Distinct().OrderBy(o => o.Name, StringComparer.Ordinal)];
        var chosen = options.Find(o => o.Id == (ownId ?? request.Id)) ?? (request.Id is null && ownId is null ? options.FirstOrDefault() : null);
        List<RoutineSlot> shown = chosen is null ? [] : [.. all.Where(s => (by switch { ByTeacher => s.FacultyId, ByRoom => s.RoomId, _ => s.ClassRoutine.SectionId }) == chosen.Id)];
        // What a department role may see without the role Teacher, it may export (SR-04).
        var canExport = shown.Count > 0 && (export.IsUniversityWide || (export.DepartmentIds.Count > 0 && by switch
        {
            ByTeacher => shown.Exists(s => export.Covers(s.Faculty.DepartmentId) || Covers(export, s)), ByRoom => true, _ => Covers(export, shown[0])
        }));
        return new WeekDto(choices, term, by, options, chosen, RoutineBook.ToWeek(shown), canExport);
    }

    public async Task<FileDownload> ExportWeekAsync(WeekRequest request, ExportFormat format, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.RoutineExport, cancellationToken);
        var week = await GetWeekAsync(request, cancellationToken);
        if (week is not { Term: { } term, Chosen: { } chosen })
            throw new NotFoundException("There is no published routine to export. Choose another one from the list.");
        if (!week.CanExport)
            throw new AccessDeniedException("This routine belongs to another department.");
        await exporter.CheckAsync(Permissions.RoutineExport, scope.IsUniversityWide ? null : scope.DepartmentIds.Cast<int?>().FirstOrDefault(), format, week.Slots.Count, cancellationToken);
        var filters = string.Create(CultureInfo.InvariantCulture, $"{week.By}: {chosen.Name}. Semester: {term.CalendarYear}, Semester {term.SemesterNo}");
        return await exporter.WriteAsync(new ExportTable("Class routine", "class-routine", [filters, exporter.ExportedOn()],
            [
                new("Day"), new("Starts"), new("Ends"), new("Course"), new("Title"), new("Type"), new("Class"), new("Teacher"), new("Room"), new("From", ExportColumnKind.Date), new("Until", ExportColumnKind.Date)
            ],
            [
                .. week.Slots.Select(s => (IReadOnlyList<object?>)
                [
                    s.Day.ToString(), s.Start.ToString("h:mm tt", CultureInfo.InvariantCulture), s.End.ToString("h:mm tt", CultureInfo.InvariantCulture), s.CourseCode, s.CourseTitle, s.Type, s.Class,
                    s.Teacher, s.Room, s.StartsOn, s.EndsOn
                ])
            ]), format, ModuleCodes.Academics, ReportCodes.Routine, filters, hasPersonalData: false, cancellationToken);
    }

    private static bool Covers(AccessScopeDto scope, RoutineSlot slot) => scope.Covers(slot.ClassRoutine.Section.Batch.Program.DepartmentId);

    private async Task<(List<OfferingTermDto> Choices, OfferingTermDto? Term)> FindTermsAsync(int? termId, CancellationToken cancellationToken)
    {
        var published = await terms.Query().AsNoTracking().Where(t => t.PublishedAt != null).OrderByDescending(t => t.CalendarYear).ThenByDescending(t => t.SemesterNo).ToListAsync(cancellationToken);
        List<OfferingTermDto> choices = [.. published.Select(t => ToChoice(t, clock.Today))];
        return (choices, choices.Find(t => t.Id == termId) ?? choices.Find(t => t.IsPresent) ?? choices.FirstOrDefault());
    }

    public static OfferingTermDto ToChoice(AcademicTerm term, DateOnly today)
    {
        var semester = AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo);
        return new OfferingTermDto(term.Id, term.CalendarYear, term.SemesterNo, semester.Contains(today), today <= semester.End);
    }

    private async Task<Plan> LoadAsync(int termId, int sectionId, string permission, CancellationToken cancellationToken)
    {
        var section = await sections.Query().AsNoTracking().Include(s => s.Batch).ThenInclude(b => b.Program).SingleOrDefaultAsync(s => s.Id == sectionId, cancellationToken)
            ?? throw new NotFoundException("This section does not exist. Choose one from the list.");
        await access.RequireForAsync(permission, section.Batch.Program.DepartmentId, cancellationToken);
        var term = await terms.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == termId && t.PublishedAt != null, cancellationToken)
            ?? throw new NotFoundException("This semester has no published academic calendar. Choose one from the list.");
        var routine = await routines.Query().SingleOrDefaultAsync(r => r.AcademicTermId == termId && r.SectionId == sectionId, cancellationToken);
        var today = clock.Today;
        var running = routine is null ? [] : await book.Whole().Where(s => s.ClassRoutineId == routine.Id && (s.EffectiveTo == null || s.EffectiveTo >= today)).ToListAsync(cancellationToken);
        return new Plan(term, section, routine, running, await book.FindTeachingAsync(termId, cancellationToken));
    }

    private async Task<SectionRoutineDetailsDto> ToDetailsAsync(Plan plan, CancellationToken cancellationToken)
    {
        var (termId, sectionId) = (plan.Term.Id, plan.Section.Id);
        var courses = await offerings.Query().AsNoTracking().Where(o => o.AcademicTermId == termId && o.SectionId == sectionId && o.Status == OfferingStatus.Active
                && (o.CurriculumCourse.CourseType == CourseType.Theory || o.CurriculumCourse.CourseType == CourseType.Sessional)).OrderBy(o => o.CurriculumCourse.Course.Code)
            .Select(o => new
            {
                o.Id, o.CurriculumCourse.Course.Code, o.CurriculumCourse.Title, o.CurriculumCourse.CourseType,
                Teachers = o.Teachers.Where(t => t.EndedAt == null).OrderBy(t => t.AssignedAt).Select(t => t.Faculty.Employee.NameEnglish).ToList()
            }).ToListAsync(cancellationToken);
        var at = BatchRule.SemesterOf(plan.Section.Batch.AdmissionYear, AcademicCalendarRule.Semester(plan.Term.CalendarYear, plan.Term.SemesterNo).Start);
        var closed = FindClosedProblem(plan);
        return new SectionRoutineDetailsDto(
            termId, plan.Term.CalendarYear, plan.Term.SemesterNo, sectionId, RoutineBook.NameOf(plan.Section), at?.YearNo, at?.SemesterNo, plan.Teaching?.Start, plan.Teaching?.End,
            plan.Routine?.PublishedAt, RoutineBook.ToWeek(plan.Slots),
            [.. courses.Select(c => new RoutineCourseDto(c.Id, c.Code, c.Title, c.CourseType.ToString(), c.Teachers, plan.Slots.Count(s => s.OfferingId == c.Id)))],
            plan.Teaching is null ? [] : await book.FindClashesAsync(plan.Slots, termId, plan.Teaching, cancellationToken), closed is null, closed, VersionOf(plan.Routine));
    }

    /// <summary>Checks the values of the form, and makes the class of them without adding it.</summary>
    private async Task<RoutineSlot> BuildAsync(Plan plan, Offering offering, RoutineSlotValues values, DayRange teaching, RoutineSlot? old, CancellationToken cancellationToken)
    {
        var teacher = offering.Teachers.SingleOrDefault(t => t.FacultyId == values.FacultyId)
            ?? throw Refuse(offering.Teachers.Count == 0 ? "Nobody teaches this course yet. Assign a teacher under Teachers of offerings first." : "This person does not teach the course. Choose a teacher from the list.");
        var room = await rooms.Query().AsNoTracking().SingleOrDefaultAsync(r => r.Id == values.RoomId && r.IsActive, cancellationToken) ?? throw Refuse("This room is not in use. Choose one from the list.");
        var periods = await FindPeriodsAsync(plan, offering, cancellationToken);
        var first = periods.Find(p => p.Id == values.FirstPeriodId) ?? throw Refuse("This period does not belong to the course type. Choose one from the list.");
        var last = values.LastPeriodId is { } id ? periods.Find(p => p.Id == id) ?? throw Refuse("The last period does not belong to the course type. Choose one from the list.") : first;
        if (last.PeriodNo < first.PeriodNo)
            throw Refuse("The class ends before it starts. Choose a later last period.");
        var isPublished = plan.Routine?.PublishedAt is not null;
        var from = isPublished && values.From is { } wanted ? wanted : await FindEarliestAsync(old, teaching, cancellationToken);
        if (RoutineRule.FindStartProblem(from, clock.Today, teaching, old is null ? null : await book.FindLastHeldAsync(old.Id, cancellationToken)) is { } problem)
            throw Refuse(problem);
        if (old is not null && isPublished && old.EffectiveTo < from)
            throw Refuse("The class ends before this day. Choose an earlier day, or add a new class.");
        if (await weeklyHolidays.Query().AnyAsync(w => w.DayOfWeek == values.Day && w.EffectiveFrom <= from && (w.EffectiveTo == null || w.EffectiveTo >= from), cancellationToken))
            throw Refuse($"{values.Day} is a weekly holiday. Choose another day.");
        return new RoutineSlot
        {
            ClassRoutine = plan.Routine ?? new ClassRoutine { SectionId = plan.Section.Id, Section = plan.Section, AcademicTermId = plan.Term.Id }, AcademicTermId = plan.Term.Id, OfferingId = offering.Id,
            Offering = offering, FacultyId = teacher.FacultyId, Faculty = teacher.Faculty, RoomId = room.Id, Room = room, DayOfWeek = values.Day, FirstPeriodId = first.Id, FirstPeriod = first,
            LastPeriodId = last.Id, LastPeriod = last, EffectiveFrom = from, EffectiveTo = old?.EffectiveTo
        };
    }

    /// <summary>The first day for a new or changed class: today or the first teaching day, and after the last class that was held.</summary>
    private async Task<DateOnly> FindEarliestAsync(RoutineSlot? slot, DayRange teaching, CancellationToken cancellationToken)
    {
        var from = clock.Today > teaching.Start ? clock.Today : teaching.Start;
        if (slot?.EffectiveFrom > from)
            from = slot.EffectiveFrom; // a class that starts later keeps its first day
        return slot is not null && await book.FindLastHeldAsync(slot.Id, cancellationToken) is { } held && held >= from ? held.AddDays(1) : from;
    }

    private async Task<Offering> FindOfferingAsync(Plan plan, int id, CancellationToken cancellationToken)
    {
        var (termId, sectionId) = (plan.Term.Id, plan.Section.Id);
        var offering = await offerings.Query().AsNoTracking().Include(o => o.CurriculumCourse).ThenInclude(c => c.Course)
            .Include(o => o.Teachers.Where(t => t.EndedAt == null)).ThenInclude(t => t.Faculty).ThenInclude(f => f.Employee)
            .SingleOrDefaultAsync(o => o.Id == id && o.AcademicTermId == termId && o.SectionId == sectionId && o.Status == OfferingStatus.Active, cancellationToken)
            ?? throw new NotFoundException("The section does not take this course in this semester. Choose one from the routine.");
        return RoutineRule.HasClasses(offering.CurriculumCourse.CourseType) ? offering : throw Refuse("Only theory and sessional courses have weekly classes.");
    }

    /// <summary>Those of the department in the semester, for the type of the course.</summary>
    private async Task<List<ClassPeriod>> FindPeriodsAsync(Plan plan, Offering offering, CancellationToken cancellationToken)
    {
        var departmentId = plan.Section.Batch.Program.DepartmentId;
        var versions = await periodSets.Query().AsNoTracking().Include(s => s.Periods).Where(s => s.DepartmentId == departmentId).ToListAsync(cancellationToken);
        var type = RoutineRule.PeriodsOf(offering.CurriculumCourse.CourseType);
        var set = ClassPeriodService.InForce(versions, AcademicCalendarRule.Semester(plan.Term.CalendarYear, plan.Term.SemesterNo).Start)
            ?? throw Refuse("The department has no class periods in this semester. The Chairman sets them under Class periods.");
        return [.. set.Periods.Where(p => p.PeriodType == type).OrderBy(p => p.PeriodNo)];
    }

    private DayRange RequireOpen(Plan plan) => FindClosedProblem(plan) is { } problem ? throw Refuse(problem) : plan.Teaching!;

    private string? FindClosedProblem(Plan plan) =>
        plan.Teaching is null ? "The calendar of this semester has no teaching period yet. The Registrar sets it under Academic calendar."
        : clock.Today > plan.Teaching.End ? "The classes of this semester have ended, so its routine cannot change any more." : null;

    private static RoutineSlot FindSlot(Plan plan, int id) => plan.Slots.SingleOrDefault(s => s.Id == id) ?? throw SlotNotFound();

    private static void RequireVersion(Plan plan, string rowVersion)
    {
        if (VersionOf(plan.Routine) != rowVersion)
            throw new ConcurrencyException();
    }

    private static string VersionOf(ClassRoutine? routine) => routine is null ? "" : Convert.ToBase64String(routine.RowVersion);

    private static NotFoundException SlotNotFound() => new("This class is not in the routine any more. Open the routine again.");

    private static BusinessRuleException Refuse(string message) => new(RoutineRule.RuleId, message);

    /// <param name="Slots">Those that hold now or later.</param>
    private sealed record Plan(AcademicTerm Term, Section Section, ClassRoutine? Routine, List<RoutineSlot> Slots, DayRange? Teaching);
}
