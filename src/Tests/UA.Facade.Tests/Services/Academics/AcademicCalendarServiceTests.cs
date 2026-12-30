using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Academics;

public class AcademicCalendarServiceTests
{
    private static readonly string Stamp = Convert.ToBase64String([1]);
    private readonly List<AcademicTerm> _terms = [new() { Id = 1, CalendarYear = 2027, SemesterNo = 1, RowVersion = [1] }];
    private readonly List<CalendarEvent> _events = [];
    private readonly List<WeeklyHoliday> _weekly =
    [
        new() { Id = 1, DayOfWeek = DayOfWeek.Friday, EffectiveFrom = new DateOnly(2000, 1, 1) },
        new() { Id = 2, DayOfWeek = DayOfWeek.Saturday, EffectiveFrom = new DateOnly(2000, 1, 1) }
    ];
    private readonly IConfigurationParameterService _parameters = Substitute.For<IConfigurationParameterService>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly FixedClock _clock = new() { Now = new(2026, 12, 23, 9, 0, 0, TimeSpan.FromHours(6)) };
    private readonly AuditContext _audit = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly AcademicCalendarService _service;

    public AcademicCalendarServiceTests()
    {
        foreach (var (code, value) in new[]
                 {
                     (ParameterCodes.RegistrationDays, 5), (ParameterCodes.LateRegistrationDays, 5), (ParameterCodes.LastRegistrationDay, 15),
                     (ParameterCodes.MakeUpDaysMin, 2), (ParameterCodes.MakeUpDaysMax, 3), (ParameterCodes.ResultSubmissionDays, 30)
                 })
            _parameters.GetIntAsync(code, null, Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(value);
        _service = new AcademicCalendarService(
            _terms.AsRepository(), _events.AsRepository(), _weekly.AsRepository(), new List<Registration>().AsRepository(), NoRegistrations.Routine(_clock), _parameters, _access, _audit, _clock, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DateOnly Date(string text) => DateOnly.Parse(text, null);

    private static List<CalendarDateInput> CompleteDates(string teachingEnd = "2027-04-15") =>
    [
        new("Teaching", Date("2027-01-03"), Date(teachingEnd)), new("SemesterFeeDue", Date("2027-01-14"), null),
        new("AttendanceLock", Date("2027-04-15"), null), new("ExamEntryForm", Date("2027-04-04"), Date("2027-04-11")),
        new("LateExamEntryForm", Date("2027-04-12"), Date("2027-04-18")), new("ExaminationFeeDue", Date("2027-04-18"), null),
        new("PreparatoryLeave", Date("2027-04-16"), Date("2027-04-30")), new("ExaminationPeriod", Date("2027-05-02"), Date("2027-05-27")),
        new("MakeUpDays", Date("2027-05-30"), Date("2027-05-31")), new("ResultDue", Date("2027-06-30"), null)
    ];

    private async Task PublishCompleteAsync()
    {
        await _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, CompleteDates()), Token);
        await _service.PublishAsync(new PublishCalendarRequest(1, Stamp), Token);
    }

    private CalendarEvent Event(CalendarEventType type) => _events.Single(e => e.EventType == type);

    [Fact]
    public async Task FRACA05_A_new_calendar_is_a_draft_without_registration_dates_until_teaching_is_set()
    {
        var id = await _service.CreateAsync(new CreateCalendarRequest(2027, 2), Token);

        var term = _terms.Single(t => t.Id == id);
        Assert.Null(term.PublishedAt);
        Assert.Empty(term.Events);
        term.RowVersion = [1];
        await _service.AddHolidayAsync(new AddHolidayRequest(id, Stamp, "Bank holiday", Date("2027-07-01"), Date("2027-07-01")), Token);
        Assert.All((await _service.GetAsync(id, Token)).RegistrationDates, d => Assert.Null(d.Start));

        await _service.SaveDatesAsync(new SaveCalendarDatesRequest(id, Stamp, [new("Teaching", Date("2027-07-11"), Date("2027-10-20"))]), Token);
        var registration = (await _service.GetAsync(id, Token)).RegistrationDates.Single(d => d.Type == "Registration");
        Assert.Equal((Date("2027-07-11"), Date("2027-07-15")), (registration.Start, registration.End)); // Sunday to Thursday
        await _parameters.Received().GetIntAsync(ParameterCodes.RegistrationDays, null, Date("2027-07-01"), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(2027, 1)] // exists
    [InlineData(1999, 1)]
    [InlineData(2027, 3)]
    public async Task FRACA05_Refuses_a_second_or_impossible_semester(int year, int semesterNo) =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(new CreateCalendarRequest(year, semesterNo), Token));

    [Fact]
    public async Task FRACA05_A_draft_may_be_incomplete_and_says_what_is_missing()
    {
        await _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, [new("Teaching", Date("2027-01-03"), Date("2027-04-15"))]), Token);

        var calendar = await _service.GetAsync(1, Token);
        Assert.Contains("the examination period", Assert.Single(calendar.Problems));
        Assert.Equal(Date("2027-01-21"), calendar.RegistrationDates.Single(d => d.Type == "LastRegistrationDay").Start);
        Assert.Equal([DayOfWeek.Friday, DayOfWeek.Saturday], calendar.WeeklyHolidays);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.PublishAsync(new PublishCalendarRequest(1, Stamp), Token));
        Assert.Null(_terms[0].PublishedAt);
    }

    [Fact]
    public async Task FRACA05_A_half_entered_reversed_or_emptied_date_is_refused()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, [new("Teaching", Date("2027-01-03"), null)]), Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, [new("Teaching", Date("2027-02-03"), Date("2027-01-03"))]), Token));
        await _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, CompleteDates()), Token);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, []), Token));
    }

    [Fact]
    public async Task FRACA05_A_complete_calendar_is_published_and_then_stays_in_order()
    {
        await PublishCompleteAsync();

        Assert.Equal(_clock.Now, _terms[0].PublishedAt);
        Assert.Empty((await _service.GetAsync(1, Token)).Problems);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.PublishAsync(new PublishCalendarRequest(1, Stamp), Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, CompleteDates("2027-04-20")), Token));
    }

    [Fact]
    public async Task FRACA05_A_published_date_that_has_passed_does_not_change()
    {
        await PublishCompleteAsync();
        _clock.Now = new(2027, 1, 20, 9, 0, 0, TimeSpan.FromHours(6));
        var dates = CompleteDates();
        dates[0] = new("Teaching", Date("2027-01-04"), Date("2027-04-15"));

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, dates), Token));
        Assert.Contains("has passed", refused.Message);
    }

    [Fact]
    public async Task BR09_A_holiday_moves_the_registration_dates_and_calling_it_off_moves_them_back()
    {
        await PublishCompleteAsync();

        await _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, " Winter storm ", Date("2027-01-05"), Date("2027-01-05")), Token);
        Assert.Equal(Date("2027-01-10"), Event(CalendarEventType.Registration).EndDate);
        Assert.Equal(Date("2027-01-24"), Event(CalendarEventType.LastRegistrationDay).StartDate);

        var holiday = Event(CalendarEventType.Holiday);
        Assert.Equal("Winter storm", holiday.Title);
        await _service.CallOffHolidayAsync(new CallOffHolidayRequest(1, Stamp, holiday.Id, " It did not come "), Token);
        Assert.Equal(_clock.Now, holiday.CancelledAt);
        Assert.Equal("It did not come", _audit.Summary);
        Assert.Equal(Date("2027-01-07"), Event(CalendarEventType.Registration).EndDate);
        Assert.False((await _service.GetAsync(1, Token)).Holidays.Single().CanCallOff);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CallOffHolidayAsync(new CallOffHolidayRequest(1, Stamp, holiday.Id, " It did not come "), Token));
    }

    [Fact]
    public async Task BR09_Registration_dates_saved_before_teaching_was_set_do_not_count()
    {
        _events.Add(new CalendarEvent
        {
            Id = 50, AcademicTermId = 1, EventType = CalendarEventType.Registration, StartDate = Date("2027-01-03"), EndDate = Date("2027-01-07")
        });

        Assert.All((await _service.GetAsync(1, Token)).RegistrationDates, d => Assert.Null(d.Start));
        await _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, [new("Teaching", Date("2027-01-24"), Date("2027-04-15"))]), Token);
        Assert.Equal((Date("2027-01-24"), Date("2027-01-28")),
            (Event(CalendarEventType.Registration).StartDate, Event(CalendarEventType.Registration).EndDate));
    }

    [Fact]
    public async Task BR09_Teaching_outside_the_semester_is_refused()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, [new("Teaching", Date("2026-12-30"), Date("2027-04-15"))]), Token));
        Assert.Contains("Set a start of teaching", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR34_A_holiday_on_a_make_up_day_moves_the_make_up_days()
    {
        await PublishCompleteAsync();

        await _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, "Eid", Date("2027-05-31"), Date("2027-05-31")), Token);
        Assert.Equal((Date("2027-05-30"), Date("2027-06-01")), (Event(CalendarEventType.MakeUpDays).StartDate, Event(CalendarEventType.MakeUpDays).EndDate));

        var holiday = Event(CalendarEventType.Holiday);
        await _service.ChangeHolidayAsync(new ChangeHolidayRequest(1, Stamp, holiday.Id, "Eid", Date("2027-05-31"), Date("2027-06-01")), Token);
        Assert.Equal(Date("2027-06-02"), Event(CalendarEventType.MakeUpDays).EndDate);
        Assert.Empty((await _service.GetAsync(1, Token)).Problems);

        await _service.CallOffHolidayAsync(new CallOffHolidayRequest(1, Stamp, holiday.Id, "Moon not seen"), Token);
        Assert.Equal((Date("2027-05-30"), Date("2027-05-31")), (Event(CalendarEventType.MakeUpDays).StartDate, Event(CalendarEventType.MakeUpDays).EndDate));
    }

    [Fact]
    public async Task BR34_A_holiday_is_called_off_also_when_the_number_of_make_up_days_is_fixed()
    {
        _parameters.GetIntAsync(ParameterCodes.MakeUpDaysMax, null, Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(2);
        await PublishCompleteAsync();
        await _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, "Eid", Date("2027-05-31"), Date("2027-05-31")), Token);

        await _service.CallOffHolidayAsync(new CallOffHolidayRequest(1, Stamp, Event(CalendarEventType.Holiday).Id, "Moon not seen"), Token);
        Assert.Equal(Date("2027-05-31"), Event(CalendarEventType.MakeUpDays).EndDate);
    }

    [Fact]
    public async Task BR34_A_holiday_can_be_declared_after_make_up_days_began_on_a_weekend()
    {
        await PublishCompleteAsync();
        Event(CalendarEventType.MakeUpDays).StartDate = Date("2027-05-28");
        _clock.Now = new(2027, 5, 30, 9, 0, 0, TimeSpan.FromHours(6));

        await _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, "Mourning day", Date("2027-05-31"), Date("2027-05-31")), Token);
        Assert.Equal((Date("2027-05-28"), Date("2027-06-01")), (Event(CalendarEventType.MakeUpDays).StartDate, Event(CalendarEventType.MakeUpDays).EndDate));
    }

    [Fact]
    public async Task BR09_Registration_dates_that_nobody_has_seen_are_not_published()
    {
        await _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, CompleteDates()), Token);
        _parameters.GetIntAsync(ParameterCodes.RegistrationDays, null, Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(7);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.PublishAsync(new PublishCalendarRequest(1, Stamp), Token));
        Assert.Null(_terms[0].PublishedAt);
    }

    [Fact]
    public async Task FRACA05_A_holiday_during_the_registration_keeps_what_has_passed()
    {
        await PublishCompleteAsync();
        _clock.Now = new(2027, 1, 5, 9, 0, 0, TimeSpan.FromHours(6));

        await _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, "Mourning day", Date("2027-01-06"), Date("2027-01-06")), Token);

        Assert.Equal((Date("2027-01-03"), Date("2027-01-10")),
            (Event(CalendarEventType.Registration).StartDate, Event(CalendarEventType.Registration).EndDate));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, "Too late", Date("2027-01-04"), Date("2027-01-04")), Token));
    }

    [Fact]
    public async Task FRACA05_A_running_holiday_can_end_earlier_but_not_start_later()
    {
        await PublishCompleteAsync();
        await _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, "Flood", Date("2027-01-04"), Date("2027-01-11")), Token);
        var id = Event(CalendarEventType.Holiday).Id;
        _clock.Now = new(2027, 1, 5, 9, 0, 0, TimeSpan.FromHours(6));

        Assert.Equal((true, false), (await _service.GetAsync(1, Token)).Holidays.Select(h => (h.CanChange, h.CanCallOff)).Single());
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ChangeHolidayAsync(new ChangeHolidayRequest(1, Stamp, id, "Flood", Date("2027-01-05"), Date("2027-01-11")), Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CallOffHolidayAsync(new CallOffHolidayRequest(1, Stamp, id, "Dry"), Token));
        await _service.ChangeHolidayAsync(new ChangeHolidayRequest(1, Stamp, id, "Flood", Date("2027-01-04"), Date("2027-01-05")), Token);

        // Working days: 3, 6, 7, 10 and 11 January.
        Assert.Equal(Date("2027-01-11"), Event(CalendarEventType.Registration).EndDate);
        _clock.Now = _clock.Now.AddDays(1);
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ChangeHolidayAsync(new ChangeHolidayRequest(1, Stamp, id, "Flood", Date("2027-01-04"), Date("2027-01-20")), Token));
    }

    [Fact]
    public async Task UI51_Calling_a_holiday_off_needs_a_reason()
    {
        await _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, "Eid", Date("2027-03-10"), Date("2027-03-12")), Token);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.CallOffHolidayAsync(new CallOffHolidayRequest(1, Stamp, Event(CalendarEventType.Holiday).Id, " "), Token));
        Assert.Null(Event(CalendarEventType.Holiday).CancelledAt);
    }

    [Theory]
    [InlineData("", "2027-02-21", "2027-02-21")]
    [InlineData("Eid", "2027-03-12", "2027-03-10")]
    [InlineData("Eid", "2027-06-30", "2027-07-02")]
    [InlineData("Taken", "2027-03-01", "2027-03-03")]
    public async Task FRACA05_Refuses_a_wrong_holiday(string title, string start, string end)
    {
        _events.Add(new CalendarEvent
        {
            Id = 50, AcademicTermId = 1, EventType = CalendarEventType.Holiday, Title = "Taken", StartDate = Date("2027-03-01"), EndDate = Date("2027-03-01")
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, title, Date(start), Date(end)), Token));
    }

    [Fact]
    public async Task BR09_Changed_parameters_show_until_the_dates_are_saved_again()
    {
        await PublishCompleteAsync();
        _parameters.GetIntAsync(ParameterCodes.RegistrationDays, null, Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(7);

        Assert.Contains("no longer match", Assert.Single((await _service.GetAsync(1, Token)).Problems));
        await _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, CompleteDates()), Token);
        Assert.Empty((await _service.GetAsync(1, Token)).Problems);
    }

    [Fact]
    public async Task SR12_Refuses_an_outdated_change() =>
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, "old", CompleteDates()), Token));

    [Fact]
    public async Task SR04_Only_those_who_set_the_calendar_get_in()
    {
        _access.RequireForAsync(Permissions.CalendarManage, null, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ListAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CreateAsync(new CreateCalendarRequest(2028, 1), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveDatesAsync(new SaveCalendarDatesRequest(1, Stamp, []), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.AddHolidayAsync(new AddHolidayRequest(1, Stamp, "Eid", Date("2027-03-10"), Date("2027-03-10")), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ChangeHolidayAsync(new ChangeHolidayRequest(1, Stamp, 1, "Eid", Date("2027-03-10"), Date("2027-03-10")), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CallOffHolidayAsync(new CallOffHolidayRequest(1, Stamp, 1, "No"), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.PublishAsync(new PublishCalendarRequest(1, Stamp), Token));
    }
}
