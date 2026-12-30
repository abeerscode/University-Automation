using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Common;
using UA.Facade.Implementation.Faculty;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;
using static UA.Facade.Tests.Fakes.TeachingCampus;

namespace UA.Facade.Tests.Services.Academics;

/// <summary>FR-ACA-11, FR-FAC-07, FR-FAC-08, FR-FAC-11: what teachers and students see of the classes, the class lists and the teaching load.</summary>
public class OwnPagesTests
{
    private const int SultanaUser = 21;
    private const int KarimUser = 22;

    private readonly TeachingCampus _teaching = new();
    private readonly FakeUser _user = new(NusratUser);
    private readonly List<RegistrationCourse> _lines = [];
    private readonly List<ExamDuty> _duties = [];
    private readonly List<ExportTable> _files = [];
    private readonly MyRoutineService _mine;
    private readonly ClassListService _lists;
    private readonly TeachingLoadService _load;
    private readonly ClassRoutine _routine;

    public OwnPagesTests()
    {
        Campus.AddDate(CalendarEventType.Holiday, new(2027, 2, 15), new(2027, 2, 15));
        _routine = _teaching.AddRoutine(Campus.SectionA, At(2027, 1, 2));
        var writer = Substitute.For<IExportFileWriter>();
        writer.Supports(Arg.Any<ExportFormat>()).Returns(true);
        writer.Write(Arg.Do<ExportTable>(_files.Add), Arg.Any<ExportFormat>()).Returns(new FileDownload("x.csv", "text/csv", []));
        var exporter = new Exporter(Campus.Access, writer, Substitute.For<IAuditLogWriter>(), Campus.UnitOfWork, Campus.Clock);
        _mine = new MyRoutineService(Campus.Students.AsRepository(), _teaching.Teachers.AsRepository(), Campus.Registrations.AsRepository(), _teaching.Routines.AsRepository(), Campus.Terms.AsRepository(),
            Campus.CalendarEvents.AsRepository(), _teaching.Sessions.AsRepository(), _teaching.Book, _user, Campus.Clock);
        var book = new AttendanceBook(Campus.Terms.AsRepository(), Campus.CalendarEvents.AsRepository(), Campus.Registrations.AsRepository(), _lines.AsRepository(), Empty<AttendanceRecord>(),
            Empty<ExcusedAbsence>(), Empty<AttendanceStanding>(), Empty<AttendanceScale>(), Empty<Entities.Faculty.MentorAssignment>(), Empty<Entities.Administration.Notification>(), Campus.Parameters,
            Campus.Notifications, Campus.Clock);
        _lists = new ClassListService(Campus.Offerings.AsRepository(), _lines.AsRepository(), book, exporter, Substitute.For<IDocumentService>(), Campus.Access, _user, Campus.Clock);
        _load = new TeachingLoadService(Campus.Terms.AsRepository(), _teaching.Teachers.AsRepository(), _teaching.Assignments.AsRepository(), _duties.AsRepository(), Empty<ExamCommitteeMember>(),
            Empty<InvigilationDuty>(), exporter, Campus.Access, Campus.Clock);
        Campus.Allow();
        Campus.Access.RequireAsync(Permissions.OwnOfferingView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [], [Roles.Teacher]));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Campus Campus => _teaching.Campus;

    [Fact]
    public async Task FRACA11_A_student_sees_the_published_week_of_the_own_section()
    {
        _teaching.AddSlot(_routine, _teaching.Theory, Sultana, DayOfWeek.Monday);
        _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionB, At(2027, 1, 2)), _teaching.AddSectionB(), Karim, DayOfWeek.Monday, roomId: 2);

        Assert.Equal(["Dr. Sultana"], (await _mine.GetAsync(null, Token))!.Slots.Select(s => s.Teacher));
        _user.UserId = KarimUser;
        Assert.Equal(["Mr. Karim"], (await _mine.GetAsync(null, Token))!.Slots.Select(s => s.Teacher));
        _user.UserId = NusratUser;
        _routine.PublishedAt = null;
        Assert.Empty((await _mine.GetAsync(null, Token))!.Slots);
        _user.UserId = 77; // neither a student nor a teacher
        Assert.Null(await _mine.GetAsync(null, Token));
    }

    [Fact]
    public async Task UI27_The_next_class_leaves_out_holidays_and_cancelled_classes_and_counts_make_up_classes()
    {
        var slot = _teaching.AddSlot(_routine, _teaching.Theory, Sultana, DayOfWeek.Monday);
        Campus.Clock.Now = At(2027, 2, 1); // a Monday
        _teaching.AddSession(slot, new(2027, 2, 8), ClassStatus.Cancelled); // and 15 February is a holiday

        var day = (await _mine.FindDayAsync(Token))!;
        Assert.Equal((1, new DateOnly(2027, 2, 22)), (day.Today.Count, day.NextOn));

        _teaching.AddSession(slot, new(2027, 2, 10), ClassStatus.Planned).RoutineSlotId = null;
        Assert.Equal(new DateOnly(2027, 2, 10), (await _mine.FindDayAsync(Token))!.NextOn);
        Assert.Equal([true, false], (await _mine.GetAsync(null, Token))!.Changes.Select(c => c.IsCancelled));

        Campus.Clock.Now = At(2027, 5, 10); // the teaching is over
        Assert.Null(await _mine.FindDayAsync(Token));
    }

    private async Task RegisterAsync()
    {
        foreach (var id in new[] { Nusrat, Rafid })
        {
            var registration = await Campus.OpenRegistrationAsync(id);
            foreach (var offering in new[] { _teaching.Theory, _teaching.Lab })
                _lines.Add(new RegistrationCourse { Id = Campus.Next(), RegistrationId = registration.Id, Registration = registration, OfferingId = offering.Id, Offering = offering });
        }
    }

    [Fact]
    public async Task FRFAC07_The_class_list_has_only_confirmed_students_after_the_registration()
    {
        await RegisterAsync();
        _user.UserId = SultanaUser;
        Campus.RegistrationOf(Nusrat).Status = RegistrationStatus.Confirmed;
        Assert.Equal([Nusrat, Rafid], (await _lists.GetAsync(_teaching.Theory.Id, 1, Token)).Students.Items.Select(s => s.StudentId));

        Campus.Clock.Now = At(2027, 1, 16);
        Assert.Equal([Nusrat], (await _lists.GetAsync(_teaching.Theory.Id, 1, Token)).Students.Items.Select(s => s.StudentId));
        Assert.Equal([("CSE-2101", 1), ("CSE-2102", 1)], (await _lists.GetMineAsync(null, Token)).Offerings.Select(o => (o.Code, o.Students)));
        await _lists.ExportAsync(_teaching.Theory.Id, ExportFormat.Csv, Token);
        Assert.Equal(Nusrat, Assert.Single(_files[0].Rows)[0]);
    }

    [Fact]
    public async Task FRFAC08_Only_the_present_teacher_and_the_department_open_a_class_list()
    {
        _user.UserId = KarimUser;
        await Assert.ThrowsAsync<AccessDeniedException>(() => _lists.GetAsync(_teaching.Theory.Id, 1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _lists.OpenPhotoAsync(_teaching.Theory.Id, Nusrat, Token));
        Assert.Empty((await _lists.GetMineAsync(null, Token)).Offerings);

        Campus.Allow(Permissions.RegistrationView);
        await _lists.GetAsync(_teaching.Theory.Id, 1, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _lists.ExportAsync(_teaching.Theory.Id, ExportFormat.Csv, Token));
    }

    [Fact]
    public async Task FRFAC02_A_guest_teacher_does_not_export_the_class_list()
    {
        _user.UserId = SultanaUser;
        _teaching.Teacher(Sultana).FacultyType = FacultyType.Guest;
        await _lists.GetAsync(_teaching.Theory.Id, 1, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _lists.ExportAsync(_teaching.Theory.Id, ExportFormat.Csv, Token));
    }

    [Fact]
    public async Task FRFAC11_The_load_divides_shared_credits_and_shows_a_replaced_teacher_without_credits()
    {
        Campus.Access.RequireAsync(Permissions.LoadView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(true, [], []));
        _teaching.Teach(_teaching.Theory, Karim); // both teach the 3 credits
        var lab = _teaching.Current(_teaching.Lab);
        lab.EndedAt = At(2027, 2, 1);
        _teaching.Teach(_teaching.Lab, Dipa).AssignedAt = At(2027, 2, 1);
        var committee = new ExamCommittee { AcademicTermId = Campus.Term.Id, Batch = Campus.Batch };
        foreach (var part in new[] { "A", "B" })
            _duties.Add(new ExamDuty { ExamCommittee = committee, FacultyId = Karim, DutyType = ExamDutyType.QuestionSetter, PaperPart = part });
        _duties.Add(new ExamDuty { ExamCommittee = committee, FacultyId = Karim, DutyType = ExamDutyType.Tabulator, EndedAt = At(2027, 2, 1) });

        var rows = (await _load.SearchAsync(new TeachingLoadRequest(null, null, null), Token)).Teachers.Items.ToDictionary(t => t.FacultyId);
        Assert.Equal((1.5m, 1.5m, 1.5m), (rows[Sultana].Credits, rows[Karim].Credits, rows[Dipa].Credits));
        Assert.Equal("CSE-2102, BSc CSE 2026 A, 20 Dec 2026 to 1 Feb 2027", Assert.Single(rows[Sultana].Replaced));
        Assert.Equal(["Question setter (2)"], rows[Karim].ExaminationDuties);
    }

    [Fact]
    public async Task SR04_Another_department_sees_only_the_work_in_its_own_courses()
    {
        _teaching.Teach(_teaching.Theory, Dipa);
        Campus.Access.RequireAsync(Permissions.LoadView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Bba], []));

        var row = Assert.Single((await _load.SearchAsync(new TeachingLoadRequest(null, null, null), Token)).Teachers.Items);
        Assert.Equal((Dipa, 1.5m), (row.FacultyId, row.Credits)); // the own teacher with all courses, and nobody of CSE

        Campus.Access.RequireAsync(Permissions.LoadView, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _load.SearchAsync(new TeachingLoadRequest(null, null, null), Token));
    }
}
