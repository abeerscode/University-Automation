using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Tests.Services.Examinations;

/// <summary>
/// FR-EXM-06, BR-29, SR-04, SR-12: the semester final from Thursday 20 May to 10 June 2027 with Algorithms, Databases and the lab for the batch 2026, and Mathematics,
/// which only Rafid sits again. Friday is the weekly holiday. It is 25 April 2027.
/// </summary>
public class ExamRoutineServiceTests
{
    private const int TeacherUser = 21;
    private static readonly ExamTimeDto Morning = new(new(10, 0), new(13, 0));
    private static readonly ExamTimeDto Afternoon = new(new(14, 0), new(17, 0));

    private readonly Campus _campus = new();
    private readonly List<RegistrationCourse> _lines = [];
    private readonly List<ExamSlot> _slots = [];
    private readonly List<ExamSitting> _sittings = [];
    private readonly List<Room> _rooms = [new() { Id = 1, Name = "Hall 1", SeatRows = 5, SeatColumns = 5, Capacity = 20 }, new() { Id = 2, Name = "301" }, new() { Id = 3, Name = "Old hall", SeatRows = 9, SeatColumns = 9, IsActive = false }];
    private readonly CurriculumCourse _databases;
    private readonly ExamEvent _exam;
    private readonly ExamRoutineBook _book;
    private readonly ExamRoutineService _service;

    public ExamRoutineServiceTests()
    {
        _campus.Clock.Now = At(2027, 4, 25);
        _databases = _campus.AddCourse("CSE-2103", CourseType.Theory, 3);
        _campus.AddOffering(_databases);
        _exam = _campus.AddExam(_campus.Algorithms, _databases, _campus.AlgorithmsLab, _campus.Mathematics);
        _exam.RowVersion = [1];
        var written = new MarkSchemeVersion { Id = 1 };
        written.Components.Add(new MarkSchemeComponent { ComponentType = MarkComponentType.SemesterFinal });
        foreach (var course in _campus.ExamCourses)
        {
            course.ExamCommittee = new ExamCommittee { Id = 1, BatchId = 1, Batch = _campus.Batch };
            course.MarkSchemeVersion = course.CurriculumCourse.CourseType == CourseType.Theory ? written : new MarkSchemeVersion { Id = 2 };
        }

        foreach (var offering in _campus.Offerings)
            offering.Teachers.Add(new OfferingTeacher { Offering = offering, Faculty = new FacultyMember { Employee = new Employee { UserAccount = new UserAccount { Id = TeacherUser } } } });
        foreach (var id in new[] { Nusrat, Rafid })
        {
            var registration = new Registration { Id = _campus.Next(), StudentId = id, AcademicTermId = _campus.Term.Id, Status = RegistrationStatus.Confirmed };
            _lines.AddRange(_campus.Offerings.Select(o => new RegistrationCourse { Id = _campus.Next(), Registration = registration, OfferingId = o.Id, Offering = o }));
        }

        var mathematics = Paper(_campus.Mathematics);
        mathematics.Entries.Add(new ExamEntryCourse { ExamCourse = mathematics, EntryType = ExamEntryType.Retake, ExamEntryForm = new ExamEntryForm { StudentId = Rafid } });
        _campus.Saving = () =>
        {
            foreach (var sitting in _sittings)
            {
                sitting.ExamCourse ??= _campus.ExamCourses.Single(c => c.Id == sitting.ExamCourseId);
                sitting.ExamSlot.ExamEvent ??= _exam;
                if (!sitting.ExamCourse.Sittings.Contains(sitting))
                    sitting.ExamCourse.Sittings.Add(sitting);
                if (!sitting.ExamSlot.Sittings.Contains(sitting))
                    sitting.ExamSlot.Sittings.Add(sitting);
            }
        };
        List<WeeklyHoliday> friday = [new() { DayOfWeek = DayOfWeek.Friday, EffectiveFrom = new(2020, 1, 1) }];
        _book = new ExamRoutineBook(_campus.ExamCourses.AsRepository(), _slots.AsRepository(), _sittings.AsRepository(), _campus.Offerings.AsRepository(), _lines.AsRepository(), _rooms.AsRepository(),
            _campus.CalendarEvents.AsRepository(), friday.AsRepository(), _campus.Students.AsRepository(), _campus.Notifications, _campus.Clock);
        _service = new ExamRoutineService(_campus.Exams.AsRepository(), _book, _campus.Access, _campus.Clock, _campus.UnitOfWork);
        AsController();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Version => Convert.ToBase64String(_exam.RowVersion);

    private ExamCourse Paper(CurriculumCourse course) => _campus.ExamCourses.Single(c => c.CurriculumCourseId == course.Id);

    [Fact]
    public async Task FREXM06_The_routine_holds_the_written_papers_with_their_students_on_working_days()
    {
        _campus.AddDate(CalendarEventType.Holiday, new(2027, 5, 20), new(2027, 5, 20));
        var result = await PlanAsync(Morning);

        Assert.Equal((3, 0), (result.Placed, result.Unplaced.Count));
        var routine = await _service.GetAsync(_exam.Id, Token);
        Assert.Equal(["CSE-2101", "CSE-2103", "MATH-1201"], routine.Papers.Select(p => p.Code).Order()); // the lab has no written paper
        Assert.Equal([2, 2, 1], routine.Papers.OrderBy(p => p.Code, StringComparer.Ordinal).Select(p => p.Students));
        Assert.Equal((1, 20), (routine.Rooms, routine.Seats)); // rooms in use with rows and columns, up to their capacity
        Assert.DoesNotContain(new DateOnly(2027, 5, 20), routine.Days);
        Assert.DoesNotContain(routine.Days, d => d.DayOfWeek == DayOfWeek.Friday);
        Assert.All(routine.Papers, p => Assert.Contains(p.Date!.Value, routine.Days));
        Assert.All(routine.Papers, p => Assert.Null(p.Problem));
        Assert.NotEqual(PlaceOf(_campus.Algorithms).ExamDate, PlaceOf(_databases).ExamDate); // BR-29
        Assert.Equal((true, true), (routine.MayPrepare, routine.MayPublish));
    }

    [Fact]
    public async Task FREXM06_A_draft_is_made_anew_or_only_completed()
    {
        await PlanAsync(Morning);
        var before = PlaceOf(_campus.Algorithms);
        await RefusedAsync(() => PlanAsync(Morning)); // nothing is open
        await PlanAsync(false, Afternoon);

        Assert.Equal(Afternoon.Start, PlaceOf(_campus.Algorithms).StartTime);
        Assert.NotNull(before.CancelledAt); // the empty slot and its sitting stay as history (BR-42)
        Assert.Equal(3, _sittings.Count(s => s.CancelledAt is null));
        Assert.Equal(6, _sittings.Count);
    }

    [Fact]
    public async Task BR29_A_paper_without_room_in_a_new_draft_loses_its_old_day()
    {
        await PlanAsync(Morning);
        (_rooms[0].SeatRows, _rooms[0].SeatColumns) = (1, 1); // room for Mathematics only
        var result = await PlanAsync(false, Afternoon);

        Assert.Equal(["CSE-2101", "CSE-2103"], result.Unplaced);
        var routine = await _service.GetAsync(_exam.Id, Token);
        Assert.Equal(["MATH-1201"], routine.Papers.Where(p => p.Date is not null).Select(p => p.Code));
        Assert.Single(_sittings, s => s.CancelledAt is null);
        Assert.Single(_slots, s => s.CancelledAt is null);
    }

    [Fact]
    public async Task FREXM06_A_draft_whose_first_day_has_come_is_corrected_and_then_published()
    {
        await PlanAsync(Morning);
        await MoveAsync(_campus.Mathematics, new(2027, 5, 20), Afternoon);
        await MoveAsync(_campus.Algorithms, new(2027, 5, 27), Morning);
        await MoveAsync(_databases, new(2027, 5, 31), Morning);
        _campus.Clock.Now = At(2027, 5, 20);

        var paper = (await _service.GetAsync(_exam.Id, Token)).Papers.Single(p => p.Code == "MATH-1201");
        Assert.True(paper.MayChange);
        Assert.Contains("come already", paper.Problem);
        await RefusedAsync(() => _service.PublishAsync(_exam.Id, Version, Token));
        Assert.Equal(1, (await PlanAsync(Morning)).Placed); // only this one gets a new day
        await _service.PublishAsync(_exam.Id, Version, Token);
        Assert.True(PlaceOf(_campus.Mathematics).ExamDate > new DateOnly(2027, 5, 20));
    }

    [Fact]
    public async Task FREXM06_A_paper_that_leaves_a_published_routine_is_told()
    {
        await PlanAsync(Morning);
        await _service.PublishAsync(_exam.Id, Version, Token);
        await _book.DropAsync(_exam, Paper(_databases), Token);
        Assert.DoesNotContain(Paper(_databases).Sittings, s => s.CancelledAt is null);
        foreach (var user in new[] { NusratUser, RafidUser, TeacherUser })
            await ToldAsync(user, NotificationEventCodes.ExamRoutineChanged, 1);
        await _book.DropAsync(_exam, Paper(_campus.AlgorithmsLab), Token); // has no paper
        await ToldAsync(NusratUser, NotificationEventCodes.ExamRoutineChanged, 1);
    }

    [Fact]
    public async Task FREXM06_The_plan_needs_seats_and_right_times()
    {
        await RefusedAsync(() => PlanAsync());
        await RefusedAsync(() => PlanAsync(new ExamTimeDto(new(13, 0), new(10, 0))));
        await RefusedAsync(() => PlanAsync(Morning, new ExamTimeDto(new(12, 0), new(15, 0))));
        _rooms[0].SeatRows = null;
        await RefusedAsync(() => PlanAsync(Morning));
        Assert.NotNull((await _service.GetAsync(_exam.Id, Token)).CannotPrepare);

        (_rooms[0].SeatRows, _rooms[0].SeatColumns) = (1, 1); // room for Mathematics only
        Assert.Equal((1, 2), await CountAsync());
        Assert.False((await _service.GetAsync(_exam.Id, Token)).MayPublish);
        await RefusedAsync(() => _service.PublishAsync(_exam.Id, Version, Token));

        async Task<(int, int)> CountAsync()
        {
            var result = await PlanAsync(Morning);
            return (result.Placed, result.Unplaced.Count);
        }
    }

    [Fact]
    public async Task BR29_A_paper_moves_only_to_a_free_day_of_the_period()
    {
        await PlanAsync(Morning);
        var taken = PlaceOf(_databases).ExamDate;
        await RefusedAsync(() => MoveAsync(_campus.Algorithms, taken, Afternoon)); // the batch sits Databases
        await RefusedAsync(() => MoveAsync(_campus.Algorithms, new(2027, 5, 21), Morning)); // Friday
        await RefusedAsync(() => MoveAsync(_campus.Algorithms, new(2027, 6, 13), Morning)); // after the period
        await RefusedAsync(() => MoveAsync(_campus.Mathematics, new(2027, 5, 19), Morning)); // the day before
        await RefusedAsync(() => MoveAsync(_campus.Mathematics, new(2027, 6, 11), Morning)); // the day after
        await MoveAsync(_campus.Mathematics, new(2027, 6, 10), Morning); // the last day
        await MoveAsync(_campus.Mathematics, new(2027, 5, 20), Morning); // the first one
        await RefusedAsync(() => MoveAsync(_campus.Algorithms, PlaceOf(_campus.Algorithms).ExamDate, Morning)); // there already

        await MoveAsync(_campus.Algorithms, new(2027, 5, 25), Afternoon);
        Assert.Equal((new DateOnly(2027, 5, 25), new TimeOnly(14, 0)), (PlaceOf(_campus.Algorithms).ExamDate, PlaceOf(_campus.Algorithms).StartTime));
        Assert.Equal(2, Paper(_campus.Algorithms).Sittings.Count);
        await _campus.Notifications.DidNotReceive().EnqueueAsync(Arg.Any<UserAccount>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>(), cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FREXM06_Two_papers_of_a_batch_change_places()
    {
        await PlanAsync(Morning);
        var (one, other) = (PlaceOf(_campus.Algorithms).ExamDate, PlaceOf(_databases).ExamDate);
        await _service.SwapAsync(_exam.Id, Paper(_campus.Algorithms).Id, Paper(_databases).Id, Version, Token);
        Assert.Equal((other, one), (PlaceOf(_campus.Algorithms).ExamDate, PlaceOf(_databases).ExamDate));
        Assert.All(_slots, s => Assert.Null(s.CancelledAt)); // the same slots
        Assert.Equal(PlaceOf(_campus.Mathematics).Id, PlaceOf(_databases).Id);
        await RefusedAsync(() => _service.SwapAsync(_exam.Id, Paper(_campus.Mathematics).Id, Paper(_databases).Id, Version, Token)); // the same time already
        await RefusedAsync(() => _service.SwapAsync(_exam.Id, Paper(_databases).Id, Paper(_databases).Id, Version, Token));
    }

    [Fact]
    public async Task FREXM06_The_publication_and_a_later_change_are_told_to_the_people_concerned()
    {
        await PlanAsync(Morning);
        await _service.PublishAsync(_exam.Id, Version, Token);
        Assert.Equal(At(2027, 4, 25), _exam.RoutinePublishedAt);
        foreach (var user in new[] { NusratUser, RafidUser, TeacherUser })
            await ToldAsync(user, NotificationEventCodes.ExamRoutinePublished, 1);
        await RefusedAsync(() => _service.PublishAsync(_exam.Id, Version, Token));
        await RefusedAsync(() => PlanAsync(false, Afternoon)); // it is not made anew

        await MoveAsync(_campus.Mathematics, new(2027, 6, 7), Afternoon);
        await ToldAsync(RafidUser, NotificationEventCodes.ExamRoutineChanged, 1);
        await ToldAsync(NusratUser, NotificationEventCodes.ExamRoutineChanged, 0); // does not sit this paper
        var dates = await _book.FindPublishedAsync([_exam.Id], Token);
        Assert.Equal((new DateOnly(2027, 6, 7), Afternoon), dates[Paper(_campus.Mathematics).Id]);
    }

    [Fact]
    public async Task SR04_The_office_prepares_the_draft_and_only_the_Controller_publishes_and_changes_it_later()
    {
        AsOffice();
        await PlanAsync(Morning);
        Assert.Equal((true, false), await MayAsync());
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.PublishAsync(_exam.Id, Version, Token));
        AsController();
        await _service.PublishAsync(_exam.Id, Version, Token);
        AsOffice();
        Assert.Equal((false, false), await MayAsync());
        await Assert.ThrowsAsync<AccessDeniedException>(() => MoveAsync(_campus.Mathematics, new(2027, 6, 7), Afternoon));

        async Task<(bool, bool)> MayAsync()
        {
            var routine = await _service.GetAsync(_exam.Id, Token);
            return (routine.MayPrepare, routine.MayPublish);
        }
    }

    [Fact]
    public async Task BR29_A_department_reads_its_own_papers_once_they_are_published()
    {
        await PlanAsync(Morning);
        AsDepartment(Cse);
        var draft = await _service.GetAsync(_exam.Id, Token);
        Assert.Equal((true, 0, 0), (draft.IsHidden, draft.Papers.Count, draft.Times.Count));
        Assert.Empty(await _book.FindPublishedAsync([_exam.Id], Token));

        AsController();
        await _service.PublishAsync(_exam.Id, Version, Token);
        AsDepartment(Cse);
        var routine = await _service.GetAsync(_exam.Id, Token);
        Assert.Equal((false, 3, false, false), (routine.IsHidden, routine.Papers.Count, routine.MayPrepare, routine.MayPublish));
        await Assert.ThrowsAsync<AccessDeniedException>(() => PlanAsync(Morning));
        AsDepartment(Bba);
        Assert.Empty((await _service.GetAsync(_exam.Id, Token)).Papers);
        Enter(false, []);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(_exam.Id, Token));
    }

    [Fact]
    public async Task FREXM06_A_holiday_declared_later_shows_which_paper_has_to_move()
    {
        await PlanAsync(Morning);
        var day = PlaceOf(_databases).ExamDate;
        _campus.AddDate(CalendarEventType.Holiday, day, day);

        var routine = await _service.GetAsync(_exam.Id, Token);
        Assert.Contains("holiday", routine.Papers.Single(p => p.Code == "CSE-2103").Problem);
        Assert.False(routine.MayPublish);
        await RefusedAsync(() => _service.PublishAsync(_exam.Id, Version, Token));
    }

    [Fact]
    public async Task FREXM06_What_was_sat_stays()
    {
        await PlanAsync(Morning);
        await _service.PublishAsync(_exam.Id, Version, Token);
        var first = _campus.ExamCourses.Where(c => c.Sittings.Count > 0).MinBy(c => PlaceOf(c.CurriculumCourse).ExamDate)!;
        _campus.Clock.Now = At(2027, 5, PlaceOf(first.CurriculumCourse).ExamDate.Day);
        await RefusedAsync(() => MoveAsync(first.CurriculumCourse, new(2027, 6, 8), Afternoon));
        Assert.False((await _service.GetAsync(_exam.Id, Token)).Papers.Single(p => p.ExamCourseId == first.Id).MayChange);

        _campus.Clock.Now = At(2027, 6, 11);
        Assert.False((await _service.GetAsync(_exam.Id, Token)).MayPrepare);
        await RefusedAsync(() => PlanAsync(Morning));
    }

    [Fact]
    public async Task SR12_A_second_person_is_found_and_a_cancelled_examination_has_no_routine()
    {
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.PlanAsync(new PlanRoutineRequest(_exam.Id, "b2xk", [Morning], true), Token));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(1, Token));
        _exam.CancelledAt = At(2027, 4, 24);
        await RefusedAsync(() => PlanAsync(Morning));
        Assert.Empty(_sittings);
    }

    private Task<PlanResultDto> PlanAsync(params ExamTimeDto[] times) => PlanAsync(true, times);

    private Task<PlanResultDto> PlanAsync(bool keepsPlaced, params ExamTimeDto[] times) => _service.PlanAsync(new PlanRoutineRequest(_exam.Id, Version, times, keepsPlaced), Token);

    private Task MoveAsync(CurriculumCourse course, DateOnly day, ExamTimeDto time) => _service.MoveAsync(new MovePaperRequest(_exam.Id, Paper(course).Id, Version, day, time), Token);

    private ExamSlot PlaceOf(CurriculumCourse course) => Paper(course).Sittings.Single(s => s.CancelledAt is null).ExamSlot;

    private static async Task RefusedAsync(Func<Task> work) => Assert.Equal("BR-29", (await Assert.ThrowsAsync<BusinessRuleException>(work)).RuleId);

    private Task ToldAsync(int userId, string code, int times) => _campus.Notifications.Received(times).EnqueueAsync(Arg.Is<UserAccount>(a => a.Id == userId), code, Arg.Any<string>(),
        Arg.Any<IReadOnlyDictionary<string, string>>(), cancellationToken: Arg.Any<CancellationToken>());

    private void AsController() => Enter(true, [], Permissions.ExamScheduleView, Permissions.ExamScheduleManage, Permissions.ExamSchedulePublish);

    private void AsOffice() => Enter(true, [], Permissions.ExamScheduleView, Permissions.ExamScheduleManage);

    private void AsDepartment(int departmentId) => Enter(false, [departmentId], Permissions.ExamScheduleView);

    private void Enter(bool isUniversityWide, int[] departments, params string[] permissions)
    {
        var (own, nowhere) = (new AccessScopeDto(isUniversityWide, departments, ["Role"]), new AccessScopeDto(false, [], []));
        _campus.Access.FindScopeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => permissions.Contains(call.ArgAt<string>(0)) ? own : nowhere);
        _campus.Access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => permissions.Contains(call.ArgAt<string>(0)) ? own : throw new AccessDeniedException("No."));
        _campus.Access.RequireForAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(call => permissions.Contains(call.ArgAt<string>(0)) && isUniversityWide ? Task.CompletedTask : throw new AccessDeniedException("No."));
    }
}
