using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;
using UA.Entities.Faculty;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Tests.Services.Academics;

/// <summary>FR-ACA-12 to FR-ACA-15, FR-ACA-18, BR-10 to BR-12, BR-43: the classes, the excused absences, and the standing that the lock fixes.</summary>
public class AttendanceTests
{
    private const int TeacherUser = 21;
    private const int OtherUser = 22;
    private const int Coordinator = 31;
    private const int Chairman = 32;
    private const string Approval = "CSE-EAB-2027-0001";
    private static readonly DateOnly Monday = new(2027, 1, 18);

    private readonly Campus _campus = new();
    private readonly FakeUser _user = new(TeacherUser);
    private readonly List<RegistrationCourse> _lines = [];
    private readonly List<ClassSession> _sessions = [];
    private readonly List<AttendanceRecord> _records = [];
    private readonly List<ExcusedAbsence> _excuses = [];
    private readonly List<AttendanceStanding> _standings = [];
    private readonly List<BackgroundJob> _jobs = [];
    private readonly List<RoutineSlot> _slots = [];
    private readonly List<FacultyMember> _teachers = [];
    private readonly Room _room = new() { Id = 1, Building = "Academic", Name = "301" };
    private readonly Offering _offering;
    private readonly ClassService _classes;
    private readonly ExcusedAbsenceService _absences;
    private readonly AttendanceLockService _lock;
    private readonly AttendanceService _views;
    private readonly List<MentorAssignment> _mentors = [];

    public AttendanceTests()
    {
        _campus.AddFee(FeeTypeCodes.NonCollegiateFine, "Non-collegiate fine", 10, 1000);
        _campus.AddDate(CalendarEventType.Teaching, new(2027, 1, 11), new(2027, 5, 9));
        _campus.AddDate(CalendarEventType.AttendanceLock, new(2027, 5, 9), new(2027, 5, 9));
        _campus.AddDate(CalendarEventType.Holiday, new(2027, 1, 25), new(2027, 1, 25));
        _offering = _campus.Offerings[0];
        _offering.Section.Batch.Program = _campus.Program;
        AddTeacher(1, TeacherUser, "Dr. Sultana", teaches: true);
        AddTeacher(2, OtherUser, "Dr. Karim", teaches: false);
        _slots.Add(new RoutineSlot
        {
            Id = 1, OfferingId = _offering.Id, Offering = _offering, FacultyId = 1, Faculty = _teachers[0], RoomId = 1, Room = _room, DayOfWeek = DayOfWeek.Monday, EffectiveFrom = new(2027, 1, 11),
            FirstPeriod = new ClassPeriod { StartTime = new(9, 0), EndTime = new(10, 0) }, LastPeriod = new ClassPeriod { StartTime = new(9, 0), EndTime = new(10, 0) },
            ClassRoutine = new ClassRoutine { PublishedAt = At(2027, 1, 2) }
        });
        var scale = new AttendanceScale { Id = 1, DepartmentId = Cse, EffectiveFrom = new(2020, 1, 1), MaximumMarks = 10 };
        scale.Bands.Add(new AttendanceScaleBand { LowerBound = 90, Marks = 10 });
        scale.Bands.Add(new AttendanceScaleBand { LowerBound = 60, Marks = 5 });
        scale.Bands.Add(new AttendanceScaleBand { LowerBound = 0, Marks = 0 });
        _campus.Parameters.GetDecimalAsync(ParameterCodes.CollegiateThreshold, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(75);
        _campus.Parameters.GetDecimalAsync(ParameterCodes.DisCollegiateThreshold, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(60);
        _campus.Parameters.GetIntAsync(ParameterCodes.ExcusedAbsenceWeeks, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(4);
        _campus.Saving = Sync;
        Enter(TeacherUser, Permissions.AttendanceRecord);

        var book = new AttendanceBook(_campus.Terms.AsRepository(), _campus.CalendarEvents.AsRepository(), _campus.Registrations.AsRepository(), _lines.AsRepository(), _records.AsRepository(),
            _excuses.AsRepository(), _standings.AsRepository(), new List<AttendanceScale> { scale }.AsRepository(), Empty<MentorAssignment>(), Empty<Notification>(), _campus.Parameters,
            _campus.Notifications, _campus.Clock);
        var routine = new RoutineBook(Empty<ClassRoutine>(), _slots.AsRepository(), _sessions.AsRepository(), _campus.CalendarEvents.AsRepository(), _campus.Students.AsRepository(),
            _teachers.AsRepository(), _campus.Notifications, _campus.Clock);
        var auditLog = Substitute.For<IAuditLogWriter>();
        _classes = new ClassService(_campus.Offerings.AsRepository(), _teachers.AsRepository(), _slots.AsRepository(), _sessions.AsRepository(), _lines.AsRepository(), _campus.Registrations.AsRepository(),
            _excuses.AsRepository(), new List<Room> { _room }.AsRepository(), Empty<UserAccount>(), book, routine, auditLog, new AuditContext(), _campus.Access, _user, _campus.Clock, _campus.UnitOfWork);
        var documents = Substitute.For<IDocumentService>();
        documents.SaveWithAsync(Arg.Any<FileUpload>(), Arg.Any<string>(), Arg.Any<Func<UploadedDocument, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<UploadedDocument, Task>>()(new UploadedDocument()));
        _campus.Approvals.RequireAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new BusinessRuleException("BR-41", "No."));
        _campus.Approvals.RequireAsync(Approval, ApprovalTypeCodes.ExcusedAbsence, Cse, ApprovingBodyCodes.DepartmentChairman, Arg.Any<CancellationToken>()).Returns(31);
        _absences = new ExcusedAbsenceService(_excuses.AsRepository(), _campus.Registrations.AsRepository(), Empty<UserAccount>(), book, documents, _campus.Approvals, _campus.Parameters, _campus.Access,
            _user, _campus.Clock, _campus.UnitOfWork);
        _lock = new AttendanceLockService(_campus.Registrations.AsRepository(), _campus.CalendarEvents.AsRepository(), _campus.Sections.AsRepository(), _standings.AsRepository(), _jobs.AsRepository(), book,
            _campus.Ledger, auditLog, new AuditContext(), _campus.Clock, _campus.UnitOfWork);
        var writer = Substitute.For<IExportFileWriter>();
        writer.Supports(Arg.Any<ExportFormat>()).Returns(true);
        writer.Write(Arg.Any<ExportTable>(), Arg.Any<ExportFormat>()).Returns(new FileDownload("x.csv", "text/csv", []));
        _views = new AttendanceService(_campus.Registrations.AsRepository(), _campus.Sections.AsRepository(), _campus.Offerings.AsRepository(), _sessions.AsRepository(), _mentors.AsRepository(),
            _campus.Students.AsRepository(), _excuses.AsRepository(), book, new Exporter(_campus.Access, writer, auditLog, _campus.UnitOfWork, _campus.Clock), _campus.Access, _user, _campus.Clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DataAccess.Interface.Common.IRepository<T> Empty<T>() where T : EntityBase => new List<T>().AsRepository();

    private void AddTeacher(int id, int userId, string name, bool teaches)
    {
        _teachers.Add(new FacultyMember { Id = id, Employee = new Employee { NameEnglish = name, UserAccountId = userId, UserAccount = new UserAccount { Id = userId } } });
        if (teaches)
            _offering.Teachers.Add(new OfferingTeacher { Id = id, OfferingId = _offering.Id, FacultyId = id });
    }

    /// <summary>The user with rights in CSE.</summary>
    private void Enter(int userId, params string[] permissions)
    {
        _user.UserId = userId;
        _campus.Allow(permissions);
        foreach (var permission in Permissions.All)
        {
            if (permissions.Contains(permission))
                _campus.Access.RequireAsync(permission, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], []));
            else
                _campus.Access.RequireAsync(permission, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));
        }

        _campus.Access.FindScopeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => permissions.Contains(call.ArgAt<string>(0)) ? new AccessScopeDto(false, [Cse], ["Role"]) : new AccessScopeDto(false, [], []));
        _campus.Access.MayAsync(Arg.Any<string>(), Cse, Arg.Any<CancellationToken>()).Returns(call => permissions.Contains(call.ArgAt<string>(0)));
    }

    private void Sync()
    {
        foreach (var registration in _campus.Registrations)
        {
            registration.AcademicTerm ??= _campus.Terms.Single(t => t.Id == registration.AcademicTermId);
            foreach (var line in registration.Courses)
                Track(_lines, line);
        }

        foreach (var session in _sessions)
        {
            (session.Offering, session.Room) = (_offering, _room);
            session.Faculty ??= _teachers.Single(t => t.Id == session.FacultyId);
            foreach (var record in session.Records)
            {
                (record.Id, record.ClassSessionId, record.ClassSession) = (_campus.Key(record)!.Value, session.Id, session);
                record.RegistrationCourse = _lines.Single(l => l.Id == record.RegistrationCourseId);
                Track(_records, record);
                Track(record.RegistrationCourse.AttendanceRecords as List<AttendanceRecord> ?? [], record);
            }
        }

        foreach (var absence in _excuses)
            absence.Registration ??= _campus.Registrations.Single(r => r.Id == absence.RegistrationId);
    }

    /// <summary>Both students are registered, and Monday's class has just begun.</summary>
    private async Task RegisterAsync()
    {
        foreach (var id in new[] { Nusrat, Rafid })
        {
            var registration = await _campus.OpenRegistrationAsync(id);
            await _campus.Registration.SubmitAsync(registration, _campus.Account(id), (await _campus.Registration.FindTermAsync(Token))!, Token);
            await _campus.PayAsync(id, SemesterFee, registration.SemesterFeeDue!);
        }

        _campus.Clock.Now = At(2027, 1, 18);
    }

    private int LineOf(string studentId) => _lines.Single(l => l.Registration.StudentId == studentId && l.OfferingId == _offering.Id).Id;

    private ClassKey Due(DateOnly date) => new(_offering.Id, null, 1, date);

    private Task RecordAsync(DateOnly date, string nusrat, string rafid, string? reason = null)
    {
        var saved = _sessions.SingleOrDefault(s => s.ClassDate == date);
        return _classes.SaveAsync(new SaveAttendanceRequest(saved is null ? Due(date) : new ClassKey(_offering.Id, saved.Id, null, null), saved is null ? "" : Convert.ToBase64String(saved.RowVersion),
            new Dictionary<int, string> { [LineOf(Nusrat)] = nusrat, [LineOf(Rafid)] = rafid }, reason), Token);
    }

    private async Task<int> RequestAsync(DateOnly from, DateOnly to, string studentId = Nusrat)
    {
        Enter(Coordinator, Permissions.ExcusedAbsenceRequest);
        var id = await _absences.RequestAsync(new ExcuseRequest(studentId, from, to, "Dr. Medical Officer", _campus.Clock.Today, null), new FileUpload("certificate.pdf", [1]), Token);
        _excuses.Single(e => e.Id == id).CreatedBy = Coordinator;
        return id;
    }

    [Fact]
    public async Task FRACA12_The_teacher_records_the_class_of_the_routine_when_it_has_begun()
    {
        await RegisterAsync();

        await RecordAsync(Monday, "Present", "Absent");

        var session = Assert.Single(_sessions);
        Assert.Equal((ClassStatus.Held, 1, Monday), (session.Status, session.FacultyId, session.ClassDate));
        Assert.Equal([AttendanceStatus.Present, AttendanceStatus.Absent], session.Records.Select(r => r.Status));
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(Monday.AddDays(7), "Present", "Present")); // a holiday
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(Monday.AddDays(14), "Present", "Present")); // still to come
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(Monday.AddDays(1), "Present", "Present")); // no class on Tuesday
    }

    [Fact]
    public async Task FRACA12_Everybody_on_the_list_needs_a_value()
    {
        await RegisterAsync();
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(Monday, "Present", ""));
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(Monday, "Present", "Asleep"));
    }

    [Fact]
    public async Task FRFAC08_Only_a_teacher_of_the_offering_records_it()
    {
        await RegisterAsync();
        Enter(OtherUser, Permissions.AttendanceRecord);
        await Assert.ThrowsAsync<AccessDeniedException>(() => RecordAsync(Monday, "Present", "Present"));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _classes.ListAsync(_offering.Id, 1, Token));

        Enter(Chairman, Permissions.AttendanceView, Permissions.AttendanceCorrect); // reads, but does not record what is open
        Assert.NotNull((await _classes.GetAsync(Due(Monday), Token)).CannotChange);
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(Monday, "Present", "Present"));
    }

    [Fact]
    public async Task FRACA12_After_three_days_only_the_Chairman_changes_it_with_a_reason()
    {
        await RegisterAsync();
        await RecordAsync(Monday, "Present", "Absent");
        _campus.Clock.Now = At(2027, 1, 21);
        await RecordAsync(Monday, "Present", "Late");
        _campus.Clock.Now = At(2027, 1, 22);
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(Monday, "Absent", "Late"));

        Enter(Chairman, Permissions.AttendanceView, Permissions.AttendanceCorrect);
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(Monday, "Absent", "Late"));
        await RecordAsync(Monday, "Absent", "Late", "The teacher mixed up two students");

        Assert.Equal("The teacher mixed up two students", Assert.Single(_sessions[0].Corrections).Reason);
        Assert.Equal(AttendanceStatus.Absent, _sessions[0].Records.First().Status);
        await Assert.ThrowsAsync<ConcurrencyException>(() => _classes.CancelAsync(new ClassKey(_offering.Id, _sessions[0].Id, null, null), "AAAA", "x", Token));
    }

    [Fact]
    public async Task FRACA12_A_cancelled_class_does_not_count_and_gets_one_make_up_class()
    {
        await RegisterAsync();
        await Assert.ThrowsAsync<BusinessRuleException>(() => _classes.CancelAsync(Due(Monday), "", " ", Token));
        await _classes.CancelAsync(Due(Monday), "", "The teacher is ill", Token);
        var cancelled = _sessions[0];
        Task<IReadOnlyList<string>> PlanAsync(DateOnly date) => _classes.PlanMakeUpAsync(new MakeUpRequest(_offering.Id, date, new(15, 0), new(16, 0), 1, cancelled.Id, []), Token);

        await Assert.ThrowsAsync<BusinessRuleException>(() => PlanAsync(new(2027, 1, 25))); // a holiday
        await Assert.ThrowsAsync<BusinessRuleException>(() => PlanAsync(new(2027, 5, 10))); // after the lock
        Assert.Empty(await PlanAsync(new(2027, 1, 20)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => PlanAsync(new(2027, 1, 21))); // made up already
        Assert.Equal(cancelled.Id, _sessions[1].MakesUpForId);
    }

    [Fact]
    public async Task BR10_An_approved_absence_is_left_out_of_the_percentage()
    {
        await RegisterAsync();
        await RecordAsync(Monday, "Absent", "Present");
        var id = await RequestAsync(Monday, Monday.AddDays(2));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _absences.ApproveAsync(id, "", Approval, Token)); // the Coordinator does not decide
        Enter(Chairman, Permissions.ExcusedAbsenceApprove);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _absences.ApproveAsync(id, "", "CSE-EAB-2027-9999", Token)); // BR-41
        await Assert.ThrowsAsync<ConcurrencyException>(() => _absences.ApproveAsync(id, "AAAA", Approval, Token));
        await _absences.ApproveAsync(id, "", Approval, Token);

        Assert.Equal((ExcusedAbsenceStatus.Approved, 31), (_excuses[0].Status, _excuses[0].ApprovalRecordId));
        await RunLockAsync();
        var standing = _standings.Single(s => s.Registration.StudentId == Nusrat);
        Assert.Equal((AttendanceStandingType.NotApplicable, (short)1), (standing.Standing, standing.Courses.First(c => c.RegistrationCourseId == LineOf(Nusrat)).ClassesExcused));
    }

    [Fact]
    public async Task BR43_Nobody_decides_the_own_request_and_a_decided_one_stays()
    {
        await RegisterAsync();
        var id = await RequestAsync(Monday, Monday);
        await Assert.ThrowsAsync<BusinessRuleException>(() => RequestAsync(Monday, Monday)); // one waits
        Enter(Coordinator, Permissions.ExcusedAbsenceApprove);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _absences.ApproveAsync(id, "", Approval, Token));

        Enter(Chairman, Permissions.ExcusedAbsenceApprove);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _absences.RefuseAsync(id, "", " ", Token));
        await _absences.RefuseAsync(id, "", "The certificate has no stamp", Token);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _absences.ApproveAsync(id, "", Approval, Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _absences.RevokeAsync(id, "", "x", Token));
    }

    [Fact]
    public async Task BR10_The_approved_days_stay_within_the_limit_and_nothing_changes_after_the_lock()
    {
        await RegisterAsync();
        await Assert.ThrowsAsync<BusinessRuleException>(() => RequestAsync(Monday, Monday.AddDays(28))); // more than 4 weeks
        await Assert.ThrowsAsync<BusinessRuleException>(() => RequestAsync(Monday, Monday, "99999999"));
        var id = await RequestAsync(Monday, Monday.AddDays(27));

        _campus.Clock.Now = At(2027, 5, 10);
        Enter(Chairman, Permissions.ExcusedAbsenceApprove);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _absences.ApproveAsync(id, "", Approval, Token));
    }

    [Fact]
    public async Task BR11_The_lock_fixes_the_standing_once_and_fines_the_non_collegiate()
    {
        await RegisterAsync();
        string[] nusrat = ["Present", "Late", "Present", "Absent", "Present"], rafid = ["Present", "Absent", "Present", "Absent", "Present"];
        for (var i = 0; i < 5; i++)
        {
            var day = Monday.AddDays(7 * (i == 0 ? 0 : i + 1));
            _campus.Clock.Now = new DateTimeOffset(day, new TimeOnly(9, 0), TimeSpan.FromHours(6));
            await RecordAsync(day, nusrat[i], rafid[i]);
        }

        await RunLockAsync();

        var (first, second) = (_standings.Single(s => s.Registration.StudentId == Nusrat), _standings.Single(s => s.Registration.StudentId == Rafid));
        Assert.Equal((AttendanceStandingType.Collegiate, 80m), (first.Standing, first.AveragePercent));
        Assert.Equal((AttendanceStandingType.NonCollegiate, 60m), (second.Standing, second.AveragePercent));
        Assert.Equal((null, 1000m), (first.FineDue, second.FineDue!.Amount));
        Assert.Equal(1000, _campus.Balance(Rafid));
        Assert.Equal(JobStatus.Completed, Assert.Single(_jobs).Status);
        Assert.Equal(0, await _lock.RunAsync(Token));
        Assert.Equal(1000, _campus.Balance(Rafid));
    }

    [Fact]
    public async Task FRACA14_Before_the_day_after_the_lock_nothing_is_fixed()
    {
        await RegisterAsync();
        _campus.Clock.Now = At(2027, 5, 9);
        Assert.Equal(0, await _lock.RunAsync(Token));
        Assert.Empty(_standings);
    }

    [Fact]
    public async Task FRACA18_The_student_is_told_when_the_standing_becomes_worse()
    {
        await RegisterAsync();
        await RecordAsync(Monday, "Present", "Absent");

        await _campus.Notifications.Received(1).EnqueueAsync(Arg.Is<UserAccount>(a => a.Id == RafidUser), NotificationEventCodes.AttendanceDisCollegiate, Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, string>>(), null, Arg.Any<CancellationToken>());
        await _campus.Notifications.DidNotReceive().EnqueueAsync(Arg.Is<UserAccount>(a => a.Id == NusratUser), NotificationEventCodes.AttendanceDisCollegiate, Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, string>>(), null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA14_The_department_the_mentor_and_the_student_see_the_same_standing()
    {
        await RegisterAsync();
        await RecordAsync(Monday, "Present", "Absent");

        Enter(Chairman, Permissions.AttendanceView);
        var all = await _views.SearchAsync(new AttendanceRequest(null, null, null, 1), Token);
        Assert.Equal([(Nusrat, 100m, "Collegiate"), (Rafid, 0m, "DisCollegiate")], all.Students.Items.Select(s => (s.StudentId, s.Average!.Value, s.Standing)));
        Assert.False(all.CanExport);
        Assert.Equal([Rafid], (await _views.SearchAsync(new AttendanceRequest(null, null, "DisCollegiate", 1), Token)).Students.Items.Select(s => s.StudentId));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _views.ExportAsync(new AttendanceRequest(null, null, null, 1), ExportFormat.Csv, Token));

        Enter(OtherUser, Permissions.OwnSectionView);
        Assert.Empty((await _views.GetMentoredAsync(null, null, 1, Token)).Sections); // mentors nobody
        _mentors.Add(new MentorAssignment { SectionId = _campus.SectionA.Id, FacultyId = 2, Faculty = _teachers[1] });
        Assert.Equal(2, (await _views.GetMentoredAsync(null, null, 1, Token)).Attendance!.Students.Items.Count);
        Assert.Equal(1, await _views.CountLowAsync(Token));
        await Assert.ThrowsAsync<NotFoundException>(() => _views.GetMentoredAsync(_campus.SectionB.Id, null, 1, Token));
        _mentors[0].EndedAt = _campus.Clock.Now;
        Assert.Empty((await _views.GetMentoredAsync(null, null, 1, Token)).Sections);

        _user.UserId = RafidUser;
        var mine = (await _views.GetMineAsync(null, Token))!;
        Assert.Equal((Rafid, "DisCollegiate", 75m, 60m, false), (mine.Attendance!.StudentId, mine.Attendance.Standing, mine.Collegiate, mine.DisCollegiate, mine.IsFixed));
        _user.UserId = Chairman;
        Assert.Null(await _views.GetMineAsync(null, Token));
    }

    [Fact]
    public async Task SR04_Another_department_sees_no_attendance()
    {
        await RegisterAsync();
        Enter(Chairman, Permissions.AttendanceView);
        _campus.Access.RequireAsync(Permissions.AttendanceView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Bba], []));
        await Assert.ThrowsAsync<NotFoundException>(() => _views.SearchAsync(new AttendanceRequest(null, _campus.SectionA.Id, null, 1), Token));
        var page = await _views.SearchAsync(new AttendanceRequest(null, null, null, 1), Token);
        Assert.Empty(page.Students.Items);
        Assert.Empty(page.Sections);
    }

    private async Task RunLockAsync()
    {
        _campus.Clock.Now = At(2027, 5, 10);
        await _lock.RunAsync(Token);
        foreach (var standing in _standings)
            standing.Registration = _campus.Registrations.Single(r => r.Id == standing.RegistrationId);
        _campus.Save();
    }
}
