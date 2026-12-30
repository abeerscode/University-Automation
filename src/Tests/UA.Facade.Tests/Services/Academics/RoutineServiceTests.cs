using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;
using static UA.Facade.Tests.Fakes.TeachingCampus;

namespace UA.Facade.Tests.Services.Academics;

/// <summary>FR-ACA-11, FR-ACA-18: the weekly classes of a section, from the draft to a change in a published routine.</summary>
public class RoutineServiceTests
{
    private static readonly DateOnly TeachingStart = new(2027, 1, 11);

    private readonly TeachingCampus _teaching = new();
    private readonly FakeUser _user = new(31);
    private readonly RoutineService _service;

    public RoutineServiceTests()
    {
        Campus.Allow(Permissions.RoutineManage);
        List<WeeklyHoliday> holidays = [new() { Id = 1, DayOfWeek = DayOfWeek.Friday, EffectiveFrom = new(2020, 1, 1) }];
        var exporter = new Exporter(Campus.Access, Substitute.For<IExportFileWriter>(), Substitute.For<IAuditLogWriter>(), Campus.UnitOfWork, Campus.Clock);
        _service = new RoutineService(_teaching.Routines.AsRepository(), _teaching.Slots.AsRepository(), Campus.Terms.AsRepository(), Campus.Sections.AsRepository(), Campus.Offerings.AsRepository(),
            _teaching.Rooms.AsRepository(), _teaching.PeriodSets.AsRepository(), holidays.AsRepository(), _teaching.Teachers.AsRepository(), _teaching.Book, exporter, Campus.Access, _user, Campus.Clock,
            Campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Campus Campus => _teaching.Campus;

    private ClassRoutine Routine => _teaching.Routines.Single(r => r.SectionId == Campus.SectionA.Id);

    private static RoutineSlotValues At9(DayOfWeek day, int teacher = Sultana, int room = 1, int period = Nine, DateOnly? from = null) => new(teacher, room, day, period, null, from);

    private Task<IReadOnlyList<string>> SaveAsync(RoutineSlotValues values, int? slotId = null, Offering? offering = null, params string[] accepted) => _service.SaveSlotAsync(
        new SaveRoutineSlotRequest(Campus.Term.Id, Campus.SectionA.Id, (offering ?? _teaching.Theory).Id, slotId,
            _teaching.Routines.Find(r => r.SectionId == Campus.SectionA.Id) is { } routine ? VersionOf(routine) : "", values, accepted), Token);

    private Task ToldAsync(int times, string code) => Campus.Notifications.Received(times).EnqueueAsync(Arg.Any<UserAccount>(), code, Arg.Any<string>(),
        Arg.Any<IReadOnlyDictionary<string, string>>(), null, Arg.Any<CancellationToken>());

    [Fact]
    public async Task FRACA11_The_first_class_makes_the_draft_and_nobody_is_told()
    {
        Assert.Empty(await SaveAsync(At9(DayOfWeek.Monday)));

        var slot = Assert.Single(_teaching.Slots);
        Assert.Equal((Sultana, TeachingStart, null), (slot.FacultyId, slot.EffectiveFrom, slot.EffectiveTo));
        Assert.Null(Routine.PublishedAt);
        await ToldAsync(0, NotificationEventCodes.RoutineChanged);
    }

    [Fact]
    public async Task FRACA11_A_class_of_a_draft_changes_in_place()
    {
        await SaveAsync(At9(DayOfWeek.Monday));
        await Assert.ThrowsAsync<BusinessRuleException>(() => SaveAsync(At9(DayOfWeek.Monday), _teaching.Slots[0].Id)); // nothing changes
        await SaveAsync(At9(DayOfWeek.Tuesday, room: 2), _teaching.Slots[0].Id);

        var slot = Assert.Single(_teaching.Slots);
        Assert.Equal((DayOfWeek.Tuesday, 2), (slot.DayOfWeek, slot.RoomId));
    }

    [Fact]
    public async Task FRACA11_A_class_of_a_published_routine_ends_and_gets_a_successor()
    {
        var slot = _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, At(2027, 1, 2)), _teaching.Theory, Sultana, DayOfWeek.Monday);
        Campus.Clock.Now = At(2027, 2, 1);
        _teaching.AddSession(slot, new(2027, 2, 1), ClassStatus.Held);
        await Assert.ThrowsAsync<BusinessRuleException>(() => SaveAsync(At9(DayOfWeek.Monday, room: 2, from: new(2027, 2, 1)), slot.Id)); // recorded already
        await Assert.ThrowsAsync<BusinessRuleException>(() => SaveAsync(At9(DayOfWeek.Monday, room: 2, from: new(2027, 1, 31)), slot.Id)); // in the past

        await SaveAsync(At9(DayOfWeek.Monday, room: 2), slot.Id);

        Assert.Equal((new DateOnly(2027, 2, 1), 1), (slot.EffectiveTo, slot.RoomId));
        Assert.Equal((new DateOnly(2027, 2, 2), 2), (_teaching.Slots[1].EffectiveFrom, _teaching.Slots[1].RoomId));
        await ToldAsync(3, NotificationEventCodes.RoutineChanged); // two students and the teacher
    }

    [Fact]
    public async Task FRACA11_A_clash_of_the_room_is_shown_and_can_be_accepted()
    {
        var other = _teaching.AddSectionB();
        _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionB, At(2027, 1, 2)), other, Karim, DayOfWeek.Monday);

        var clash = Assert.Single(await SaveAsync(At9(DayOfWeek.Monday)));
        Assert.EndsWith("have the same room at the same time.", clash);
        Assert.Single(_teaching.Slots); // not saved
        Assert.Empty(await SaveAsync(At9(DayOfWeek.Monday), accepted: clash));
        Assert.Equal(2, _teaching.Slots.Count);
    }

    [Fact]
    public async Task FRACA11_Classes_clash_by_time_and_not_by_period()
    {
        _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, null), _teaching.Theory, Sultana, DayOfWeek.Monday, Ten);

        var clash = Assert.Single(await SaveAsync(At9(DayOfWeek.Monday, room: 2, period: LabNine), offering: _teaching.Lab)); // 9:00 to 10:30
        Assert.EndsWith("have the same teacher and section at the same time.", clash);
        Assert.Empty(await SaveAsync(At9(DayOfWeek.Tuesday, room: 2, period: LabNine), offering: _teaching.Lab));
    }

    [Fact]
    public async Task FRACA11_The_values_of_a_class_are_checked()
    {
        foreach (var values in new[]
        {
            At9(DayOfWeek.Friday), At9(DayOfWeek.Monday, teacher: Karim), At9(DayOfWeek.Monday, room: 3), At9(DayOfWeek.Monday, period: LabNine),
            new RoutineSlotValues(Sultana, 1, DayOfWeek.Monday, Ten, Nine, null)
        })
            Assert.Equal("FR-ACA-11", (await Assert.ThrowsAsync<BusinessRuleException>(() => SaveAsync(values))).RuleId);
        Assert.Empty(_teaching.Slots);
    }

    [Fact]
    public async Task FRACA11_After_the_last_class_day_the_routine_stays()
    {
        Campus.Clock.Now = At(2027, 5, 9);
        await SaveAsync(At9(DayOfWeek.Sunday));
        Campus.Clock.Now = At(2027, 5, 10);
        await Assert.ThrowsAsync<BusinessRuleException>(() => SaveAsync(At9(DayOfWeek.Monday)));
    }

    [Fact]
    public async Task FRACA11_Publishing_tells_the_section_and_its_teachers_once()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.PublishAsync(Campus.Term.Id, Campus.SectionA.Id, "", [], Token)); // no class yet
        await SaveAsync(At9(DayOfWeek.Monday));
        Assert.Empty(await _service.PublishAsync(Campus.Term.Id, Campus.SectionA.Id, VersionOf(Routine), [], Token));

        Assert.Equal((Campus.Clock.Now, 31), (Routine.PublishedAt, Routine.PublishedBy));
        await ToldAsync(3, NotificationEventCodes.RoutinePublished);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.PublishAsync(Campus.Term.Id, Campus.SectionA.Id, VersionOf(Routine), [], Token));
    }

    [Fact]
    public async Task FRACA11_A_routine_with_a_clash_is_published_only_when_it_is_accepted()
    {
        var other = _teaching.AddSectionB();
        _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionB, At(2027, 1, 2)), other, Karim, DayOfWeek.Monday);
        _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, null), _teaching.Theory, Sultana, DayOfWeek.Monday);

        var clash = Assert.Single(await _service.PublishAsync(Campus.Term.Id, Campus.SectionA.Id, VersionOf(Routine), [], Token));
        Assert.Null(Routine.PublishedAt);
        Assert.Empty(await _service.PublishAsync(Campus.Term.Id, Campus.SectionA.Id, VersionOf(Routine), [clash], Token));
        Assert.NotNull(Routine.PublishedAt);
    }

    [Fact]
    public async Task FRACA11_A_class_taken_out_of_a_draft_never_was_and_a_published_one_ends()
    {
        var draft = _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, null), _teaching.Theory, Sultana, DayOfWeek.Monday);
        await _service.EndSlotAsync(draft.Id, VersionOf(Routine), null, Token);
        Assert.NotNull(draft.CancelledAt);

        Routine.PublishedAt = At(2027, 1, 2);
        var slot = _teaching.AddSlot(Routine, _teaching.Theory, Sultana, DayOfWeek.Tuesday);
        Campus.Clock.Now = At(2027, 2, 1);
        await _service.EndSlotAsync(slot.Id, VersionOf(Routine), new(2027, 3, 1), Token);
        Assert.Equal((new DateOnly(2027, 2, 28), null), (slot.EffectiveTo, slot.CancelledAt));
    }

    [Fact]
    public async Task SR12_SR04_An_old_page_or_another_department_changes_nothing()
    {
        await SaveAsync(At9(DayOfWeek.Monday));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.PublishAsync(Campus.Term.Id, Campus.SectionA.Id, "b2xk", [], Token));
        Campus.Allow();
        await Assert.ThrowsAsync<AccessDeniedException>(() => SaveAsync(At9(DayOfWeek.Tuesday)));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.EndSlotAsync(_teaching.Slots[0].Id, VersionOf(Routine), null, Token));
        Assert.Single(_teaching.Slots);
    }

    [Fact]
    public async Task FRFAC02_A_part_time_teacher_sees_only_the_own_week()
    {
        var other = _teaching.AddSectionB();
        _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, At(2027, 1, 2)), _teaching.Theory, Sultana, DayOfWeek.Monday);
        _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionB, At(2027, 1, 2)), other, Karim, DayOfWeek.Tuesday);
        Campus.Access.RequireAsync(Permissions.RoutineView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [], [Roles.Teacher]));
        _user.UserId = 22;

        Assert.Equal(["Mr. Karim"], (await _service.GetWeekAsync(new WeekRequest(null, null, null), Token)).Slots.Select(s => s.Teacher)); // the own week first
        Assert.Equal(["Dr. Sultana"], (await _service.GetWeekAsync(new WeekRequest(null, "Section", Campus.SectionA.Id), Token)).Slots.Select(s => s.Teacher));

        _teaching.Teacher(Karim).FacultyType = FacultyType.PartTime;
        var week = await _service.GetWeekAsync(new WeekRequest(null, "Section", Campus.SectionA.Id), Token);
        Assert.Equal(["Mr. Karim"], week.Slots.Select(s => s.Teacher));
        Assert.Equal([Karim], week.Choices.Select(o => o.Id));
    }

    [Fact]
    public async Task SR04_Another_department_does_not_see_the_routine_of_a_section_and_no_draft_is_shown()
    {
        _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, At(2027, 1, 2)), _teaching.Theory, Sultana, DayOfWeek.Monday);
        Campus.Access.RequireAsync(Permissions.RoutineView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Bba], []));
        Assert.Empty((await _service.GetWeekAsync(new WeekRequest(null, "Section", Campus.SectionA.Id), Token)).Slots);

        Campus.Access.RequireAsync(Permissions.RoutineView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], []));
        Assert.Single((await _service.GetWeekAsync(new WeekRequest(null, "Section", Campus.SectionA.Id), Token)).Slots);
        Routine.PublishedAt = null;
        Assert.Empty((await _service.GetWeekAsync(new WeekRequest(null, "Section", Campus.SectionA.Id), Token)).Slots);
    }

    [Fact]
    public async Task FRACA18_Weekly_classes_follow_the_start_of_the_teaching()
    {
        var slot = _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, null), _teaching.Theory, Sultana, DayOfWeek.Monday);
        var later = _teaching.AddSlot(Routine, _teaching.Theory, Sultana, DayOfWeek.Tuesday);
        later.EffectiveFrom = new(2027, 3, 1);

        await _teaching.Book.MoveStartAsync(Campus.Term.Id, TeachingStart, new(2027, 1, 18), Token);
        Assert.Equal((new DateOnly(2027, 1, 18), new DateOnly(2027, 3, 1)), (slot.EffectiveFrom, later.EffectiveFrom));
    }

    [Fact]
    public async Task FRACA18_A_cancelled_offering_has_no_classes_any_more()
    {
        var slot = _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, At(2027, 1, 2)), _teaching.Theory, Sultana, DayOfWeek.Monday);
        Campus.Clock.Now = At(2027, 2, 1);
        var held = _teaching.AddSession(slot, new(2027, 2, 1), ClassStatus.Held);
        var planned = _teaching.AddSession(slot, new(2027, 2, 10), ClassStatus.Planned);

        await _teaching.Book.EndOfferingAsync(_teaching.Theory.Id, "Too few students", Token);
        Assert.Equal((new DateOnly(2027, 2, 1), ClassStatus.Held, ClassStatus.Cancelled), (slot.EffectiveTo, held.Status, planned.Status));
        await ToldAsync(3, NotificationEventCodes.RoutineChanged);
    }
}
