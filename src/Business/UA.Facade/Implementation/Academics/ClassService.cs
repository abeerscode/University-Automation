using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Common;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// FR-ACA-12, BR-10, FR-FAC-08. The routine and the holidays say which classes are due; a class gets its row when it is recorded, cancelled or planned as a make-up class (ACA2).
/// Every change writes the row of the class, whose RowVersion finds a second person (SR-12).
/// </summary>
internal sealed class ClassService(
    IRepository<Offering> offerings, IRepository<FacultyMember> teachers, IRepository<RoutineSlot> slots, IRepository<ClassSession> classes, IRepository<RegistrationCourse> lines,
    IRepository<Registration> registrations, IRepository<ExcusedAbsence> excuses, IRepository<Room> rooms, IRepository<UserAccount> accounts, AttendanceBook book, RoutineBook routine,
    IAuditLogWriter auditLog, AuditContext auditContext, IAccessService access, ICurrentUser currentUser, IClock clock, IUnitOfWork unitOfWork) : IClassService
{
    /// <summary>How far ahead the list goes, for a class that has to be cancelled.</summary>
    private const int DaysAhead = 14;
    private const string ToRecord = "ToRecord", Upcoming = "Upcoming";

    public async Task<MyClassesDto> GetMineAsync(int? termId, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.AttendanceRecord, cancellationToken);
        var (choices, term) = await book.FindTermsAsync(termId, cancellationToken);
        if (term is null || await FindTeacherIdAsync(cancellationToken) is not { } teacherId || await book.FindTermAsync(term.Id, cancellationToken) is not { } dates)
            return new MyClassesDto(choices, term, null, false, []);
        var mine = await MineIn(term.Id, teacherId).ToListAsync(cancellationToken);
        var ids = mine.ConvertAll(o => o.Id);
        var students = await lines.Query().Where(l => ids.Contains(l.OfferingId)).Where(book.OnClassList(dates)).GroupBy(l => l.OfferingId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var held = await classes.Query().Where(c => ids.Contains(c.OfferingId) && c.Status == ClassStatus.Held).GroupBy(c => c.OfferingId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var open = (await FindOpenAsync(mine, dates, teacherId, cancellationToken)).ToLookup(c => c.Key.OfferingId);
        return new MyClassesDto(choices, term, dates.LockOn, dates.IsLockedOn(clock.Today),
        [
            .. mine.OrderBy(o => o.CurriculumCourse.Course.Code, StringComparer.Ordinal).ThenBy(o => o.Section.Name, StringComparer.Ordinal).Select(o => new MyClassOfferingDto(
                o.Id, o.CurriculumCourse.Course.Code, o.CurriculumCourse.Title, o.CurriculumCourse.CourseType.ToString(), RoutineBook.NameOf(o.Section), students.GetValueOrDefault(o.Id),
                held.GetValueOrDefault(o.Id), open[o.Id].Count()))
        ]);
    }

    public async Task<OfferingClassesDto> ListAsync(int offeringId, int pageNumber, CancellationToken cancellationToken = default)
    {
        var at = await LoadAsync(offeringId, cancellationToken);
        var saved = await classes.Query().AsNoTracking().Include(c => c.Room).Include(c => c.Faculty).ThenInclude(f => f.Employee).Include(c => c.Records)
            .Where(c => c.OfferingId == offeringId).ToListAsync(cancellationToken);
        var weekly = await SlotsOf([offeringId]).ToListAsync(cancellationToken);
        List<ClassDto> all = [.. saved.Select(c => ToDto(c, at.Offering.Id))];
        var known = saved.Where(c => c.RoutineSlotId is not null).Select(c => (c.RoutineSlotId!.Value, c.ClassDate)).ToHashSet();
        var last = clock.Today.AddDays(DaysAhead);
        foreach (var slot in weekly)
            all.AddRange(DaysOf(slot, at.Term, last).Where(day => !known.Contains((slot.Id, day))).Select(day => ToDto(slot, day)));
        List<ClassDto> ordered = [.. all.OrderByDescending(c => c.Date).ThenByDescending(c => c.Start)];
        var page = ListPaging.PageFor(pageNumber, ordered.Count);
        return new OfferingClassesDto(Describe(at),
            new PagedResult<ClassDto>([.. ordered.Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)], page, ListPaging.PageSize, ordered.Count),
            at.IsTeacher && FindPlanProblem(at) is null);
    }

    public async Task<ClassSheetDto> GetAsync(ClassKey key, CancellationToken cancellationToken = default)
    {
        var at = await LoadAsync(key.OfferingId, cancellationToken);
        var found = await FindAsync(at, key, forChange: false, cancellationToken);
        var (editor, problem) = FindEditor(at, found.Session);
        var recorded = found.Session.Records.Count > 0;
        var list = await FindListAsync(at, found.Session, cancellationToken);
        var date = found.Session.ClassDate;
        var registrationIds = list.Select(l => l.RegistrationId).ToList();
        var excused = (await excuses.Query().Where(e => registrationIds.Contains(e.RegistrationId) && e.Status == ExcusedAbsenceStatus.Approved && e.FromDate <= date && e.ToDate >= date)
            .Select(e => e.RegistrationId).ToListAsync(cancellationToken)).ToHashSet();
        var statuses = found.Session.Records.ToDictionary(r => r.RegistrationCourseId, r => r.Status.ToString());
        List<ClassCorrectionDto> corrections = [];
        if (found.Session.Corrections.Count > 0)
        {
            var authors = found.Session.Corrections.Select(c => c.CreatedBy).Distinct().ToList();
            var names = await accounts.Query().Where(a => authors.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
            corrections = [.. found.Session.Corrections.OrderBy(c => c.Id).Select(c => new ClassCorrectionDto(c.CreatedAt, c.CreatedBy is { } by ? names.GetValueOrDefault(by, "Unknown") : "System", c.Reason))];
        }

        return new ClassSheetDto(Describe(at), found.Session.Id == 0 ? ToDto(found.Slot!, date) : ToDto(found.Session, at.Offering.Id),
            [.. list.Select(l => new ClassStudentDto(l.LineId, l.StudentId, l.Name, recorded ? statuses.GetValueOrDefault(l.LineId) : null, excused.Contains(l.RegistrationId)))],
            found.Session.RecordedAt is { } saved ? AttendanceRule.ChangeableUntil(saved) : null, problem, editor == Editor.Chairman, FindRecordProblem(at, found.Session) ?? (list.Count == 0
                ? "Nobody is on the class list. The students come onto it with their registration." : null),
            corrections, found.Session.Id == 0 ? "" : Convert.ToBase64String(found.Session.RowVersion));
    }

    public Task SaveAsync(SaveAttendanceRequest request, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var at = await LoadAsync(request.Key.OfferingId, cancellationToken);
        var session = await OpenAsync(at, request.Key, request.RowVersion, request.Reason, cancellationToken);
        if (FindRecordProblem(at, session) is { } problem)
            throw Refuse(problem);
        var list = await FindListAsync(at, session, cancellationToken);
        if (list.Count == 0)
            throw Refuse("Nobody is on the class list, so there is no attendance to record.");
        var chosen = new Dictionary<int, AttendanceStatus>();
        foreach (var student in list)
            chosen[student.LineId] = request.Statuses.TryGetValue(student.LineId, out var text) && Enum.TryParse<AttendanceStatus>(text, out var status) && Enum.IsDefined(status)
                ? status : throw Refuse($"{student.StudentId} {student.Name} has no attendance yet. The class list may have changed; choose present, late or absent for everybody.");

        var lineIds = chosen.Keys.ToList();
        var which = registrations.Query().Where(book.Counts(at.Term)).Where(r => r.Courses.Any(l => lineIds.Contains(l.Id)));
        var tells = at.Term.LastRegistrationDay < clock.Today;
        var before = tells ? await book.ComputeAsync(at.Term, which, cancellationToken) : [];
        var isFirst = session.Records.Count == 0;
        (session.Status, session.CancellationReason, session.RecordedAt) = (ClassStatus.Held, null, session.RecordedAt ?? clock.Now);
        foreach (var (lineId, status) in chosen)
            if (session.Records.SingleOrDefault(r => r.RegistrationCourseId == lineId) is { } record)
                record.Status = status;
            else
                session.Records.Add(new AttendanceRecord { ClassSession = session, RegistrationCourseId = lineId, OfferingId = session.OfferingId, Status = status });
        try
        {
            // One entry stands for the whole class (ACA2, audit log), but not for a change after the 3 days: there every value is logged (FR-SEC-07).
            auditContext.SkipsNewRows = isFirst && session.Corrections.Count == 0;
            if (auditContext.SkipsNewRows)
                await auditLog.AddAsync(AuditAction.Created, ModuleCodes.Academics, "aca.ClassSession", null, $"Attendance of {NameOf(at, session)}: "
                    + string.Join(", ", chosen.Values.GroupBy(s => s).OrderBy(g => g.Key).Select(g => string.Create(CultureInfo.InvariantCulture, $"{g.Count()} {g.Key.ToString().ToLowerInvariant()}"))), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            auditContext.SkipsNewRows = false;
        }

        if (tells)
            await book.TellAsync(at.Term, before, await book.ComputeAsync(at.Term, which, cancellationToken), cancellationToken);
    }, cancellationToken);

    public Task CancelAsync(ClassKey key, string rowVersion, string reason, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason is missing. Say why the class is cancelled.");
        var at = await LoadAsync(key.OfferingId, cancellationToken);
        var session = await OpenAsync(at, key, rowVersion, reason, cancellationToken);
        if (session.Status == ClassStatus.Cancelled)
            throw Refuse("This class is cancelled already.");
        var which = registrations.Query().Where(book.Counts(at.Term)).Where(r => r.Courses.Any(l => l.AttendanceRecords.Any(a => a.ClassSessionId == session.Id)));
        var tells = at.Term.LastRegistrationDay < clock.Today && session.Records.Count > 0;
        var before = tells ? await book.ComputeAsync(at.Term, which, cancellationToken) : [];
        (session.Status, session.CancellationReason, session.RecordedAt) = (ClassStatus.Cancelled, reason.Trim(), session.RecordedAt ?? clock.Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (session.ClassDate >= clock.Today)
            await routine.TellClassAsync(at.Offering, session.FacultyId, cancellationToken);
        if (tells)
            await book.TellAsync(at.Term, before, await book.ComputeAsync(at.Term, which, cancellationToken), cancellationToken);
    }, cancellationToken);

    public async Task<MakeUpFormDto> GetMakeUpFormAsync(int offeringId, CancellationToken cancellationToken = default)
    {
        var at = await LoadAsync(offeringId, cancellationToken);
        var (from, to) = RequirePlan(at);
        var open = await FindUnmadeAsync(offeringId, cancellationToken);
        return new MakeUpFormDto(Describe(at),
            [.. (await rooms.Query().AsNoTracking().Where(r => r.IsActive).OrderBy(r => r.Building).ThenBy(r => r.Name).ToListAsync(cancellationToken))
                .Select(r => new RoomChoiceDto(r.Id, RoutineBook.NameOf(r), r.RoomType.ToString(), r.Capacity))],
            [.. open.Select(c => new OptionDto(c.Id, string.Create(CultureInfo.InvariantCulture, $"{DateText.Show(c.ClassDate)}, {c.StartTime:h:mm tt}")))], from, to,
            ClassPeriodRule.MinutesOf(RoutineRule.PeriodsOf(at.Offering.CurriculumCourse.CourseType)));
    }

    public async Task<IReadOnlyList<string>> PlanMakeUpAsync(MakeUpRequest request, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> clashes = [];
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var at = await LoadAsync(request.OfferingId, cancellationToken);
            var (from, to) = RequirePlan(at);
            if (request.Date < from || request.Date > to)
                throw Refuse($"A make-up class lies between {DateText.Show(from)} and {DateText.Show(to)}. Choose another day.");
            if (at.Term.IsHoliday(request.Date))
                throw Refuse($"{DateText.Show(request.Date)} is a holiday of the calendar. Choose another day.");
            if (request.End <= request.Start)
                throw Refuse("The class ends before it starts. Correct the times.");
            if (request.MakesUpForId is { } wanted && !(await FindUnmadeAsync(request.OfferingId, cancellationToken)).Exists(c => c.Id == wanted))
                throw Refuse("The cancelled class has a make-up class already. Choose another one, or none.");
            var room = await rooms.Query().AsNoTracking().SingleOrDefaultAsync(r => r.Id == request.RoomId && r.IsActive, cancellationToken) ?? throw Refuse("This room is not in use. Choose one from the list.");
            var makeUp = new ClassSession
            {
                OfferingId = request.OfferingId, Offering = at.Offering, ClassDate = request.Date, StartTime = request.Start, EndTime = request.End, RoomId = room.Id, FacultyId = at.TeacherId!.Value,
                MakesUpForId = request.MakesUpForId, Status = ClassStatus.Planned
            };
            clashes = await routine.FindClashesAsync(makeUp, cancellationToken);
            if (clashes.Except(request.AcceptedClashes).Any())
                return;
            clashes = [];
            makeUp.Offering = null!; // read without tracking
            await classes.AddAsync(makeUp, cancellationToken);
            if (request.Date >= clock.Today)
                await routine.TellClassAsync(at.Offering, makeUp.FacultyId, cancellationToken);
        }, cancellationToken);
        return clashes;
    }

    public async Task<IReadOnlyList<ClassToRecordDto>?> FindToRecordAsync(CancellationToken cancellationToken = default)
    {
        if ((await access.FindScopeAsync(Permissions.AttendanceRecord, cancellationToken)).Roles.Count == 0 || await FindTeacherIdAsync(cancellationToken) is not { } teacherId)
            return null;
        var (_, present) = await book.FindTermsAsync(null, cancellationToken);
        if (present is not { IsPresent: true } || await book.FindTermAsync(present.Id, cancellationToken) is not { } term || term.IsLockedOn(clock.Today))
            return null;
        var mine = await MineIn(present.Id, teacherId).ToListAsync(cancellationToken);
        return mine.Count == 0 ? null : await FindOpenAsync(mine, term, teacherId, cancellationToken);
    }

    /// <summary>The classes whose time has come without a record, the oldest first: those of the teacher, and those of somebody who does not teach the offering any more.</summary>
    private async Task<List<ClassToRecordDto>> FindOpenAsync(List<Offering> mine, AttendanceTerm term, int teacherId, CancellationToken cancellationToken)
    {
        var (all, byId, now) = (mine.ConvertAll(o => o.Id), mine.ToDictionary(o => o.Id), clock.Now);
        var ids = await lines.Query().Where(l => all.Contains(l.OfferingId)).Where(book.OnClassList(term)).Select(l => l.OfferingId).Distinct().ToListAsync(cancellationToken); // without a student there is nothing to record
        var saved = await classes.Query().AsNoTracking().Where(c => ids.Contains(c.OfferingId)).Select(c => new { c.Id, c.OfferingId, c.RoutineSlotId, c.ClassDate, c.StartTime, c.Status, c.FacultyId })
            .ToListAsync(cancellationToken);
        var known = saved.Where(c => c.RoutineSlotId is not null).Select(c => (c.RoutineSlotId!.Value, c.ClassDate)).ToHashSet();
        bool IsMine(int offeringId, int holderId) => holderId == teacherId || byId[offeringId].Teachers.All(t => t.FacultyId != holderId);
        ClassToRecordDto Row(ClassKey key, DateOnly date, TimeOnly start) =>
            new(key, date, start, byId[key.OfferingId].CurriculumCourse.Course.Code, RoutineBook.NameOf(byId[key.OfferingId].Section));

        var found = saved.Where(c => c.Status == ClassStatus.Planned && IsMine(c.OfferingId, c.FacultyId) && HasBegun(c.ClassDate, c.StartTime, now))
            .Select(c => Row(new ClassKey(c.OfferingId, c.Id, null, null), c.ClassDate, c.StartTime)).ToList();
        foreach (var slot in await SlotsOf(ids).ToListAsync(cancellationToken))
            if (IsMine(slot.OfferingId, slot.FacultyId))
                found.AddRange(DaysOf(slot, term, clock.Today).Where(day => !known.Contains((slot.Id, day)) && HasBegun(day, slot.FirstPeriod.StartTime, now))
                    .Select(day => Row(new ClassKey(slot.OfferingId, null, slot.Id, day), day, slot.FirstPeriod.StartTime)));
        return [.. found.OrderBy(c => c.Date).ThenBy(c => c.Start)];
    }

    private IQueryable<Offering> MineIn(int termId, int teacherId) => Whole().Where(o => o.AcademicTermId == termId && o.Status == OfferingStatus.Active
        && (o.CurriculumCourse.CourseType == CourseType.Theory || o.CurriculumCourse.CourseType == CourseType.Sessional) && o.Teachers.Any(t => t.FacultyId == teacherId && t.EndedAt == null));

    private IQueryable<Offering> Whole() => offerings.Query().AsNoTracking().Include(o => o.CurriculumCourse).ThenInclude(c => c.Course)
        .Include(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program).Include(o => o.Teachers.Where(t => t.EndedAt == null));

    /// <summary>The weekly classes of published routines: a draft binds nobody.</summary>
    private IQueryable<RoutineSlot> SlotsOf(List<int> offeringIds) => slots.Query().AsNoTracking().Include(s => s.FirstPeriod).Include(s => s.LastPeriod).Include(s => s.Room)
        .Include(s => s.Faculty).ThenInclude(f => f.Employee).Where(s => offeringIds.Contains(s.OfferingId) && s.CancelledAt == null && s.ClassRoutine.PublishedAt != null);

    /// <summary>The days on which a weekly class is due: in the teaching period, before the lock and not on a holiday of the calendar.</summary>
    private static IEnumerable<DateOnly> DaysOf(RoutineSlot slot, AttendanceTerm term, DateOnly last)
    {
        if (term.Teaching is not { } teaching || term.LastClassDay is not { } end)
            yield break;
        var first = slot.EffectiveFrom > teaching.Start ? slot.EffectiveFrom : teaching.Start;
        if (slot.EffectiveTo < end)
            end = slot.EffectiveTo.Value;
        if (last < end)
            end = last;
        for (var day = first.AddDays(((int)slot.DayOfWeek - (int)first.DayOfWeek + 7) % 7); day <= end; day = day.AddDays(7))
            if (!term.IsHoliday(day))
                yield return day;
    }

    private async Task<int?> FindTeacherIdAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        return await teachers.Query().Where(t => t.Employee.UserAccountId == userId).Select(t => (int?)t.Id).SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>FR-FAC-08: only a teacher with a current assignment and the readers of the department reach an offering.</summary>
    private async Task<Place> LoadAsync(int offeringId, CancellationToken cancellationToken)
    {
        var offering = await Whole().SingleOrDefaultAsync(o => o.Id == offeringId, cancellationToken) ?? throw NotFound();
        var departmentId = offering.Section.Batch.Program.DepartmentId;
        var teacherId = await FindTeacherIdAsync(cancellationToken);
        var isTeacher = teacherId is not null && offering.Teachers.Any(t => t.FacultyId == teacherId);
        if (isTeacher)
            await access.RequireAsync(Permissions.AttendanceRecord, cancellationToken);
        else
            await access.RequireForAsync(Permissions.AttendanceView, departmentId, cancellationToken);
        if (!RoutineRule.HasClasses(offering.CurriculumCourse.CourseType))
            throw Refuse("Only theory and sessional courses have classes.");
        return new Place(offering, await book.FindTermAsync(offering.AcademicTermId, cancellationToken) ?? throw NotFound(), teacherId, isTeacher, departmentId,
            await access.MayAsync(Permissions.AttendanceCorrect, departmentId, cancellationToken));
    }

    /// <summary>The class for a change, after every check of who may do it now. A class that is due gets its row here.</summary>
    private async Task<ClassSession> OpenAsync(Place at, ClassKey key, string rowVersion, string? reason, CancellationToken cancellationToken)
    {
        var (session, _) = await FindAsync(at, key, forChange: true, cancellationToken);
        if ((session.Id == 0 ? "" : Convert.ToBase64String(session.RowVersion)) != rowVersion)
            throw new ConcurrencyException();
        var (editor, problem) = FindEditor(at, session);
        if (problem is not null)
            throw Refuse(problem);
        if (editor == Editor.Chairman)
        {
            await access.RequireForAsync(Permissions.AttendanceCorrect, at.DepartmentId, cancellationToken);
            if (string.IsNullOrWhiteSpace(reason))
                throw Refuse("The 3 days for changes are over. Give the reason for the change.");
            session.Corrections.Add(new ClassSessionCorrection { ClassSession = session, Reason = reason.Trim() });
        }

        if (session.Id == 0)
            await classes.AddAsync(session, cancellationToken);
        else
            classes.Update(session);
        return session;
    }

    private async Task<(ClassSession Session, RoutineSlot? Slot)> FindAsync(Place at, ClassKey key, bool forChange, CancellationToken cancellationToken)
    {
        var offeringId = at.Offering.Id;
        var query = classes.Query();
        if (!forChange)
            query = query.AsNoTracking().Include(c => c.Room).Include(c => c.Faculty).ThenInclude(f => f.Employee);
        query = query.AsSplitQuery().Include(c => c.Records).Include(c => c.Corrections).Where(c => c.OfferingId == offeringId);
        if (key.SessionId is { } id)
            return (await query.SingleOrDefaultAsync(c => c.Id == id, cancellationToken) ?? throw NotFound(), null);
        if (key is not { SlotId: { } slotId, Date: { } date })
            throw NotFound();
        if (await query.SingleOrDefaultAsync(c => c.RoutineSlotId == slotId && c.ClassDate == date, cancellationToken) is { } saved)
            return (saved, null);
        var slot = await SlotsOf([offeringId]).SingleOrDefaultAsync(s => s.Id == slotId, cancellationToken) ?? throw NotFound();
        if (!DaysOf(slot, at.Term, date).Contains(date))
            throw Refuse($"There is no class on {DateText.Show(date)}: it is a holiday, or outside the routine. Choose a class from the list.");
        return (new ClassSession
        {
            OfferingId = offeringId, RoutineSlotId = slot.Id, ClassDate = date, StartTime = slot.FirstPeriod.StartTime, EndTime = slot.LastPeriod.EndTime, RoomId = slot.RoomId, FacultyId = slot.FacultyId,
            Status = ClassStatus.Held
        }, slot);
    }

    /// <summary>FR-ACA-12: the teacher for 3 days after the first save, then only the Chairman. Nobody after the lock.</summary>
    private (Editor Editor, string? Problem) FindEditor(Place at, ClassSession session)
    {
        if (at.Offering.Status != OfferingStatus.Active)
            return (Editor.Nobody, "The course is cancelled in this semester, so its classes cannot change any more.");
        if (at.Term.IsLockedOn(clock.Today))
            return (Editor.Nobody, $"The attendance was locked after {DateText.Show(at.Term.LockOn!.Value)}. Nothing can be changed any more.");
        var isHolder = at.IsTeacher && (session.FacultyId == at.TeacherId || at.Offering.Teachers.All(t => t.FacultyId != session.FacultyId)); // Q-47
        var isOpen = session.RecordedAt is not { } saved || clock.Today <= AttendanceRule.ChangeableUntil(saved);
        if (isHolder && isOpen)
            return (Editor.Teacher, null);
        if (!isOpen && at.MayCorrect)
            return (Editor.Chairman, null);
        return (Editor.Nobody, isOpen
            ? at.IsTeacher ? "Another teacher of the course holds this class and records it." : "The teacher of the class records it, and can change it for 3 days. After that the Chairman can."
            : "The 3 days for changes are over. The Chairman of the department can still change the class.");
    }

    /// <summary>Why the attendance of the class cannot be entered now.</summary>
    private string? FindRecordProblem(Place at, ClassSession session) =>
        !HasBegun(session.ClassDate, session.StartTime, clock.Now) ? "The class has not begun. Record the attendance when it is held."
        : session.Id != 0 && session.RecordedAt is null && at.Term.IsHoliday(session.ClassDate) ? $"{DateText.Show(session.ClassDate)} became a holiday of the calendar. Cancel this class." : null;

    private static bool HasBegun(DateOnly date, TimeOnly start, DateTimeOffset now) => date.ToDateTime(start) <= now.DateTime;

    /// <summary>The class list, or for a recorded class those who are in it: whoever joined later has no row for it (ACA2, open point 13).</summary>
    private async Task<List<ListedStudent>> FindListAsync(Place at, ClassSession session, CancellationToken cancellationToken)
    {
        var (offeringId, known) = (at.Offering.Id, session.Records.Select(r => r.RegistrationCourseId).ToList());
        // A class of the first weeks still has the rows of students who were never confirmed. They stay, but nobody sees or changes them any more (FR-ACA-09).
        var onlyConfirmed = at.Term.LastRegistrationDay < clock.Today;
        var query = known.Count > 0 ? lines.Query().Where(l => known.Contains(l.Id) && (!onlyConfirmed || l.Registration.Status == RegistrationStatus.Confirmed)) : lines.Query().Where(l => l.OfferingId == offeringId).Where(book.OnClassList(at.Term));
        return await query.OrderBy(l => l.Registration.StudentId).Select(l => new ListedStudent(l.Id, l.RegistrationId, l.Registration.StudentId, l.Registration.Student.NameEnglish)).ToListAsync(cancellationToken);
    }

    private Task<List<ClassSession>> FindUnmadeAsync(int offeringId, CancellationToken cancellationToken) => classes.Query().AsNoTracking()
        .Where(c => c.OfferingId == offeringId && c.Status == ClassStatus.Cancelled && c.RoutineSlotId != null
            && !classes.Query().Any(m => m.MakesUpForId == c.Id && m.Status != ClassStatus.Cancelled)).OrderBy(c => c.ClassDate).ToListAsync(cancellationToken);

    private (DateOnly From, DateOnly To) RequirePlan(Place at)
    {
        if (!at.IsTeacher)
            throw new AccessDeniedException("Only a teacher of the course adds a make-up class.");
        return FindPlanProblem(at) is { } problem ? throw Refuse(problem) : (at.Term.Teaching!.Start, at.Term.LastClassDay!.Value);
    }

    private string? FindPlanProblem(Place at) =>
        at.Offering.Status != OfferingStatus.Active ? "The course is cancelled in this semester."
        : at.Term.Teaching is null ? "The calendar of this semester has no teaching period yet."
        : at.Term.IsLockedOn(clock.Today) || clock.Today > at.Term.LastClassDay ? "The classes of this semester have ended, so no make-up class can be added." : null;

    private ClassOfferingDto Describe(Place at) => new(
        at.Offering.Id, at.Term.Term.Id, at.Term.Term.CalendarYear, at.Term.Term.SemesterNo, at.Offering.CurriculumCourse.Course.Code, at.Offering.CurriculumCourse.Title,
        at.Offering.CurriculumCourse.CourseType.ToString(), RoutineBook.NameOf(at.Offering.Section), at.Term.LockOn, at.Term.IsLockedOn(clock.Today));

    private static ClassDto ToDto(ClassSession c, int offeringId) => new(
        new ClassKey(offeringId, c.Id, null, null), c.ClassDate, c.StartTime, c.EndTime, RoutineBook.NameOf(c.Room), c.Faculty.Employee.NameEnglish, c.Status.ToString(), c.RoutineSlotId is null,
        c.Records.Count(r => r.Status == AttendanceStatus.Present), c.Records.Count(r => r.Status == AttendanceStatus.Late), c.Records.Count(r => r.Status == AttendanceStatus.Absent), c.CancellationReason);

    private ClassDto ToDto(RoutineSlot slot, DateOnly day) => new(
        new ClassKey(slot.OfferingId, null, slot.Id, day), day, slot.FirstPeriod.StartTime, slot.LastPeriod.EndTime, RoutineBook.NameOf(slot.Room), slot.Faculty.Employee.NameEnglish,
        HasBegun(day, slot.FirstPeriod.StartTime, clock.Now) ? ToRecord : Upcoming, false, 0, 0, 0, null);

    private static string NameOf(Place at, ClassSession session) =>
        $"{at.Offering.CurriculumCourse.Course.Code}, {RoutineBook.NameOf(at.Offering.Section)}, {DateText.Show(session.ClassDate)}, {session.StartTime.ToString("h:mm tt", CultureInfo.InvariantCulture)}";

    private static BusinessRuleException Refuse(string problem) => new(AttendanceRule.RuleId, problem);

    private static NotFoundException NotFound() => new("This class does not exist. Choose one from the list.");

    private enum Editor
    {
        Nobody,
        Teacher,
        Chairman
    }

    private sealed record Place(Offering Offering, AttendanceTerm Term, int? TeacherId, bool IsTeacher, int DepartmentId, bool MayCorrect);

    private sealed record ListedStudent(int LineId, int RegistrationId, string StudentId, string Name);
}
