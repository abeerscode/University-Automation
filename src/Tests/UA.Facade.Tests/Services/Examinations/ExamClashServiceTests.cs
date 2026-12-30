using NSubstitute;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Rules.Academics;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;

namespace UA.Facade.Tests.Services.Examinations;

/// <summary>
/// FR-EXM-07, BR-34, Q-35: on Monday 24 May 2027, 10 AM, Nusrat and Rafid sit Algorithms, and Rafid sits Mathematics again at the same time. The make-up days are 13 to
/// 15 June; Friday is the weekly holiday. It is 9 May, and the routine is published.
/// </summary>
public class ExamClashServiceTests
{
    private static readonly DateOnly Monday = new(2027, 5, 24);
    private static readonly DateOnly First = new(2027, 6, 13);
    private static readonly ExamTimeDto Morning = new(new(10, 0), new(13, 0));
    private static readonly ExamTimeDto Afternoon = new(new(14, 0), new(17, 0));

    private readonly Campus _campus = new();
    private readonly List<ExamSlot> _slots = [];
    private readonly List<ExamSitting> _sittings = [];
    private readonly List<WeeklyHoliday> _weekly = [new() { DayOfWeek = DayOfWeek.Friday, EffectiveFrom = new(2020, 1, 1) }];
    private readonly ExamEvent _exam;
    private readonly ExamMakeUpBook _book;
    private readonly ExamClashService _service;

    public ExamClashServiceTests()
    {
        _campus.Clock.Now = At(2027, 5, 9);
        _campus.AddDate(CalendarEventType.MakeUpDays, First, First.AddDays(2));
        _exam = _campus.AddExam(_campus.Algorithms, _campus.Mathematics);
        (_exam.RowVersion, _exam.RoutinePublishedAt) = ([1], At(2027, 5, 1));
        Sit(_campus.Algorithms, Monday);
        Sit(_campus.Mathematics, Monday);
        Enter(Nusrat, (_campus.Algorithms, ExamEntryType.Regular));
        Enter(Rafid, (_campus.Algorithms, ExamEntryType.Regular), (_campus.Mathematics, ExamEntryType.Retake));
        _campus.Saving = Sync;
        Sync();
        List<Room> rooms = [new() { Id = 1, Name = "Hall 1", SeatRows = 5, SeatColumns = 4, Capacity = 20 }];
        _book = new ExamMakeUpBook(_campus.EntryLines.AsRepository(), _slots.AsRepository(), _sittings.AsRepository(), _campus.CalendarEvents.AsRepository(), _weekly.AsRepository(), _campus.Notifications,
            _campus.Clock);
        _service = new ExamClashService(_campus.Exams.AsRepository(), rooms.AsRepository(), _book, _campus.Access, _campus.Clock, _campus.UnitOfWork);
        As(Permissions.ExamScheduleManage, Permissions.ExamSchedulePublish);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Version => Convert.ToBase64String(_exam.RowVersion);

    private ExamEntryCourse Retake => _campus.EntryLines.Single(l => l.EntryType == ExamEntryType.Retake);

    private ExamCourse Mathematics => _campus.ExamCourses.Single(c => c.CurriculumCourseId == _campus.Mathematics.Id);

    [Fact]
    public async Task FREXM07_The_clash_is_listed_with_its_student_and_the_second_paper_moves_to_a_make_up_day()
    {
        var before = await GetAsync();
        var clash = Assert.Single(before.Clashes);
        Assert.Equal(("MATH-1201", Monday, Morning), (clash.Code, clash.Date, clash.Time));
        Assert.Equal(new ClashStudentDto(Rafid, "Rafid Hasan", "CSE-2101"), Assert.Single(clash.Students));
        Assert.Equal([First, First.AddDays(1), First.AddDays(2)], before.MakeUpDays);

        await PlaceAsync(First, Afternoon);

        var after = await GetAsync();
        Assert.Empty(after.Clashes);
        var makeUp = Assert.Single(after.MakeUps);
        Assert.Equal((First, Afternoon, true, null, true), (makeUp.Date, makeUp.Time, makeUp.IsNeeded, makeUp.Problem, makeUp.MayChange));
        Assert.True(Retake.MakeUpSitting!.IsMakeUp && Retake.MakeUpSitting.ExamSlot.IsMakeUp);
        Assert.Equal(3, _sittings.Count(s => s.CancelledAt is null)); // the ordinary one stays for the others
        await ToldAsync(RafidUser, 1);
        await ToldAsync(NusratUser, 0);
    }

    [Fact]
    public async Task BR34_The_make_up_paper_is_on_a_free_make_up_day()
    {
        await RefusedAsync(() => PlaceAsync(Monday.AddDays(1), Morning)); // inside the examination period
        await RefusedAsync(() => PlaceAsync(First, new ExamTimeDto(new(13, 0), new(10, 0))));
        _campus.AddDate(CalendarEventType.Holiday, First, First);
        await RefusedAsync(() => PlaceAsync(First, Morning));
        Sit(_campus.Algorithms, First.AddDays(1), replaces: true); // Algorithms itself is there now
        Sync();
        await RefusedAsync(() => PlaceAsync(First.AddDays(1), Morning));
        Assert.Null(Retake.MakeUpSitting);
    }

    [Fact]
    public async Task FREXM07_A_make_up_paper_moves_and_goes_back_when_there_is_no_clash_any_more()
    {
        await PlaceAsync(First, Morning);
        var first = Retake.MakeUpSitting!;
        await RefusedAsync(() => PlaceAsync(First, Morning, first.Id)); // there already
        await PlaceAsync(First.AddDays(1), Afternoon, first.Id);
        Assert.Equal((true, true), (first.CancelledAt is not null, first.ExamSlot.CancelledAt is not null)); // kept as history
        var second = Retake.MakeUpSitting!;
        Assert.Equal(First.AddDays(1), second.ExamSlot.ExamDate);

        await RefusedAsync(() => _service.ReturnAsync(_exam.Id, second.Id, Version, Token)); // Algorithms is still at that time
        Sit(_campus.Algorithms, Monday.AddDays(2), replaces: true);
        Sync();
        Assert.False(Assert.Single((await GetAsync()).MakeUps).IsNeeded);
        await _service.ReturnAsync(_exam.Id, second.Id, Version, Token);
        Assert.Null(Retake.MakeUpSitting);
        Assert.NotNull(second.CancelledAt);
        var now = await GetAsync();
        Assert.Equal((0, 0), (now.Clashes.Count, now.MakeUps.Count));
    }

    [Fact]
    public async Task Q35_A_holiday_on_a_make_up_day_moves_the_paper_to_the_next_working_day_and_tells_the_student()
    {
        await PlaceAsync(First, Morning);
        _campus.Notifications.ClearReceivedCalls();
        var working = new WorkingDays([new(DayOfWeek.Friday, new(2020, 1, 1), null)], [new DayRange(First, First)]);

        await _book.FollowCalendarAsync(_campus.Term.Id, working, Token);
        Sync();

        Assert.Equal((First.AddDays(1), new TimeOnly(10, 0)), (Retake.MakeUpSitting!.ExamSlot.ExamDate, Retake.MakeUpSitting.ExamSlot.StartTime));
        Assert.Single(_slots, s => s is { IsMakeUp: true, CancelledAt: null });
        await ToldAsync(RafidUser, 1);
        await _book.FollowCalendarAsync(_campus.Term.Id, working, Token);
        await ToldAsync(RafidUser, 1); // nothing moved the second time
    }

    [Fact]
    public async Task SR04_Only_the_examination_office_sees_the_clashes_and_only_the_Controller_changes_a_published_routine()
    {
        As(Permissions.ExamScheduleManage);
        Assert.False((await GetAsync()).MayChange);
        await Assert.ThrowsAsync<AccessDeniedException>(() => PlaceAsync(First, Morning));
        _exam.RoutinePublishedAt = null; // a draft is the work of the office
        Assert.True((await GetAsync()).MayChange);
        await PlaceAsync(First, Morning);
        await ToldAsync(RafidUser, 0); // a draft is told to nobody

        As(Permissions.ExamScheduleView);
        await Assert.ThrowsAsync<AccessDeniedException>(GetAsync);
        await Assert.ThrowsAsync<AccessDeniedException>(() => PlaceAsync(First.AddDays(1), Morning));
    }

    [Fact]
    public async Task SR12_A_second_person_is_found_and_nothing_moves_after_the_make_up_days()
    {
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.PlaceAsync(new MakeUpPaperRequest(_exam.Id, "b2xk", Mathematics.Id, null, First, Morning), Token));
        await Assert.ThrowsAsync<NotFoundException>(() => PlaceAsync(First, Morning, 999));
        _campus.Clock.Now = At(2027, 6, 15);
        Assert.NotNull((await GetAsync()).CannotChange);
        await RefusedAsync(() => PlaceAsync(First.AddDays(2), Morning));
        Assert.Null(Retake.MakeUpSitting);
    }

    private Task<ExamClashesDto> GetAsync() => _service.GetAsync(_exam.Id, Token);

    private Task PlaceAsync(DateOnly day, ExamTimeDto time, int? sittingId = null) => _service.PlaceAsync(new MakeUpPaperRequest(_exam.Id, Version, Mathematics.Id, sittingId, day, time), Token);

    private static async Task RefusedAsync(Func<Task> work) => Assert.Equal("BR-34", (await Assert.ThrowsAsync<BusinessRuleException>(work)).RuleId);

    private Task ToldAsync(int userId, int times) => _campus.Notifications.Received(times).EnqueueAsync(Arg.Is<UserAccount>(a => a.Id == userId), NotificationEventCodes.ExamRoutineChanged, Arg.Any<string>(),
        Arg.Any<IReadOnlyDictionary<string, string>>(), cancellationToken: Arg.Any<CancellationToken>());

    /// <summary>An ordinary sitting in the morning.</summary>
    private void Sit(CurriculumCourse course, DateOnly day, bool replaces = false)
    {
        var paper = _campus.ExamCourses.Single(c => c.CurriculumCourseId == course.Id);
        if (replaces)
            foreach (var old in paper.Sittings.Where(s => s.CancelledAt is null))
                old.CancelledAt = _campus.Clock.Now;
        var slot = new ExamSlot { Id = _campus.Next(), ExamEventId = _exam.Id, ExamEvent = _exam, ExamDate = day, StartTime = Morning.Start, EndTime = Morning.End };
        _slots.Add(slot);
        _sittings.Add(new ExamSitting { Id = _campus.Next(), ExamSlotId = slot.Id, ExamSlot = slot, ExamEventId = _exam.Id, ExamCourseId = paper.Id });
    }

    private void Enter(string studentId, params (CurriculumCourse Course, ExamEntryType Type)[] courses)
    {
        var form = new ExamEntryForm { Id = _campus.Next(), ExamEventId = _exam.Id, ExamEvent = _exam, StudentId = studentId, Student = _campus.Student(studentId) };
        foreach (var (course, type) in courses)
        {
            var paper = _campus.ExamCourses.Single(c => c.CurriculumCourseId == course.Id);
            form.Courses.Add(new ExamEntryCourse { ExamEntryForm = form, ExamEventId = _exam.Id, ExamCourseId = paper.Id, ExamCourse = paper, EntryType = type });
        }

        _campus.Forms.Add(form);
        _campus.Save();
    }

    private void As(params string[] permissions)
    {
        _campus.Allow(permissions);
        _campus.Access.FindScopeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => new AccessScopeDto(permissions.Contains(call.ArgAt<string>(0)), [], []));
    }

    /// <summary>What EF Core does when it saves.</summary>
    private void Sync()
    {
        foreach (var slot in _slots)
            slot.ExamEvent ??= _exam;
        foreach (var sitting in _sittings)
        {
            sitting.ExamSlotId = sitting.ExamSlot.Id;
            sitting.ExamCourse ??= _campus.ExamCourses.Single(c => c.Id == sitting.ExamCourseId);
            Track(sitting.ExamCourse.Sittings, sitting);
            Track(sitting.ExamSlot.Sittings, sitting);
        }

        foreach (var line in _campus.EntryLines)
            line.MakeUpSittingId = line.MakeUpSitting?.Id;

        static void Track(ICollection<ExamSitting> rows, ExamSitting row)
        {
            if (!rows.Contains(row))
                rows.Add(row);
        }
    }
}
