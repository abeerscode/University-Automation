using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// FR-ACA-05. A change of a date also updates its semester, so that two changes at the same moment are detected through the
/// semester's RowVersion (SR-12). The registration dates are never typed: they follow from BR-09, the start of teaching,
/// the parameters and the holidays (Q-34), and are worked out again with every change.
/// </summary>
internal sealed class AcademicCalendarService(
    IRepository<AcademicTerm> terms, IRepository<CalendarEvent> events, IRepository<WeeklyHoliday> weeklyHolidays, IRepository<Registration> registrations, RoutineBook routine,
    IConfigurationParameterService parameters, IAccessService access, AuditContext auditContext, IClock clock, IUnitOfWork unitOfWork) : IAcademicCalendarService
{
    public async Task<IReadOnlyList<CalendarListItemDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.CalendarManage, null, cancellationToken);
        var rows = await terms.Query().AsNoTracking().OrderByDescending(t => t.CalendarYear).ThenByDescending(t => t.SemesterNo)
            .ToListAsync(cancellationToken);
        var shown = await events.Query().AsNoTracking()
            .Where(e => e.EventType == CalendarEventType.Teaching || e.EventType == CalendarEventType.ExaminationPeriod)
            .ToListAsync(cancellationToken);
        return [.. rows.Select(t =>
        {
            var teaching = shown.SingleOrDefault(e => e.AcademicTermId == t.Id && e.EventType == CalendarEventType.Teaching);
            var examination = shown.SingleOrDefault(e => e.AcademicTermId == t.Id && e.EventType == CalendarEventType.ExaminationPeriod);
            return new CalendarListItemDto(t.Id, t.CalendarYear, t.SemesterNo, t.PublishedAt is not null,
                teaching?.StartDate, teaching?.EndDate, examination?.StartDate, examination?.EndDate);
        })];
    }

    public async Task<AcademicCalendarDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.CalendarManage, null, cancellationToken);
        var term = await terms.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == id, cancellationToken) ?? throw NotFound();
        var rows = await events.Query().AsNoTracking().Where(e => e.AcademicTermId == id).ToListAsync(cancellationToken);
        var semester = AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo);
        var weekly = await LoadWeeklyAsync(cancellationToken);
        var days = DaysOf(weekly, rows);
        var values = await LoadParametersAsync(semester.Start, cancellationToken);
        var dates = DatesOf(rows);
        if (!dates.ContainsKey(CalendarEventType.Teaching)) // then there is nothing to count from
            foreach (var type in AcademicCalendarRule.Calculated)
                dates.Remove(type);

        var problems = AcademicCalendarRule.FindProblems(semester, dates, days, values).ToList();
        if (dates.TryGetValue(CalendarEventType.Teaching, out var teaching))
        {
            var expected = AcademicCalendarRule.Registration(semester, teaching.Start, days, values);
            if (expected is null)
                problems.Insert(0, RegistrationProblem);
            else if (expected.Any(e => dates.GetValueOrDefault(e.Key) != e.Value))
                problems.Insert(0, "The registration dates no longer match the start of teaching and the configuration parameters. Open the dates and save them again.");
        }

        return new AcademicCalendarDto(
            term.Id, term.CalendarYear, term.SemesterNo, semester.Start, semester.End, term.PublishedAt,
            [.. AcademicCalendarRule.SetByRegistrar.Concat(AcademicCalendarRule.Optional).Select(ToDto)], [.. AcademicCalendarRule.Calculated.Select(ToDto)],
            [.. rows.Where(e => e.EventType == CalendarEventType.Holiday).OrderBy(e => e.StartDate).ThenBy(e => e.Id)
                .Select(e => new HolidayDto(e.Id, e.Title!, e.StartDate, e.EndDate, e.CancelledAt,
                    e.CancelledAt is null && (term.PublishedAt is null || e.EndDate >= clock.Today),
                    e.CancelledAt is null
                    && (term.PublishedAt is null || AcademicCalendarRule.FindPastHolidayProblem(e.StartDate, clock.Today) is null)))],
            [.. weekly.Where(w => w.From <= semester.End && (w.To is null || w.To >= semester.Start)).Select(w => w.Day).Distinct().Order()],
            teaching is null ? null : days.Count(teaching),
            problems, Convert.ToBase64String(term.RowVersion));

        CalendarDateDto ToDto(CalendarEventType type)
        {
            var range = dates.GetValueOrDefault(type);
            return new CalendarDateDto(type.ToString(), AcademicCalendarRule.IsSingleDay(type), range?.Start, range?.End);
        }
    }

    public async Task<int> CreateAsync(CreateCalendarRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.CalendarManage, null, cancellationToken);
        if (request.CalendarYear is < 2000 or > 2100)
            throw new BusinessRuleException(AcademicCalendarRule.RuleId, "The year must be between 2000 and 2100. Enter the calendar year of the semester.");
        if (request.SemesterNo is not (1 or 2))
            throw new BusinessRuleException("BR-02", "A year has two semesters: 1 (January to June) and 2 (July to December). Choose one of them.");
        if (await terms.Query().AnyAsync(t => t.CalendarYear == request.CalendarYear && t.SemesterNo == request.SemesterNo, cancellationToken))
            throw new BusinessRuleException(AcademicCalendarRule.RuleId,
                $"Semester {request.SemesterNo} of {request.CalendarYear} has a calendar already. Open it from the list.");

        var term = new AcademicTerm { CalendarYear = (short)request.CalendarYear, SemesterNo = (byte)request.SemesterNo };
        await terms.AddAsync(term, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return term.Id;
    }

    public async Task SaveDatesAsync(SaveCalendarDatesRequest request, CancellationToken cancellationToken = default)
    {
        var (term, rows) = await LoadForChangeAsync(request.CalendarId, request.RowVersion, cancellationToken);
        foreach (var type in AcademicCalendarRule.SetByRegistrar.Concat(AcademicCalendarRule.Optional))
        {
            var input = request.Dates.SingleOrDefault(d => d.Type == type.ToString());
            var end = AcademicCalendarRule.IsSingleDay(type) ? input?.Start : input?.End;
            if (input?.Start is null && end is null)
            {
                if (rows.Any(e => e.EventType == type))
                    throw Refuse($"A date that was set can be changed but not left empty. Enter {AcademicCalendarRule.Name(type)}.");
                continue;
            }
            if (input?.Start is not { } start || end is not { } last)
                throw Refuse($"Enter both the start and the end of {AcademicCalendarRule.Name(type)}.");
            if (last < start)
                throw Refuse($"The end of {AcademicCalendarRule.Name(type)} is before its start. Correct one of the two.");
            await SetAsync(term, rows, type, new DayRange(start, last), cancellationToken);
        }
        await FinishAsync(term, rows, cancellationToken);
    }

    public async Task AddHolidayAsync(AddHolidayRequest request, CancellationToken cancellationToken = default)
    {
        var (term, rows) = await LoadForChangeAsync(request.CalendarId, request.RowVersion, cancellationToken);
        var title = CheckHoliday(term, rows, null, request.Title, request.Start, request.End);
        CheckHolidayIsNotPast(term, request.Start);

        var before = DaysOf(await LoadWeeklyAsync(cancellationToken), rows);
        var holiday = new CalendarEvent
        {
            AcademicTermId = term.Id, EventType = CalendarEventType.Holiday, Title = title, StartDate = request.Start, EndDate = request.End
        };
        await events.AddAsync(holiday, cancellationToken);
        rows.Add(holiday);
        await KeepMakeUpDaysAsync(term, rows, before, cancellationToken);
        await FinishAsync(term, rows, cancellationToken);
    }

    public async Task ChangeHolidayAsync(ChangeHolidayRequest request, CancellationToken cancellationToken = default)
    {
        var (term, rows) = await LoadForChangeAsync(request.CalendarId, request.RowVersion, cancellationToken);
        var holiday = FindHoliday(rows, request.HolidayId);
        var title = CheckHoliday(term, rows, holiday.Id, request.Title, request.Start, request.End);
        if (term.PublishedAt is not null && holiday.EndDate < clock.Today)
            throw Refuse($"{holiday.Title} is over, and the published calendar of a past day does not change. Leave it as it is.");
        if (term.PublishedAt is not null && AcademicCalendarRule.FindPastProblem(CalendarEventType.Holiday,
                new DayRange(holiday.StartDate, holiday.EndDate), new DayRange(request.Start, request.End), clock.Today) is { } past)
            throw Refuse(past);
        var before = DaysOf(await LoadWeeklyAsync(cancellationToken), rows);
        holiday.Title = title;
        holiday.StartDate = request.Start;
        holiday.EndDate = request.End;
        await KeepMakeUpDaysAsync(term, rows, before, cancellationToken);
        await FinishAsync(term, rows, cancellationToken);
    }

    public async Task CallOffHolidayAsync(CallOffHolidayRequest request, CancellationToken cancellationToken = default)
    {
        var (term, rows) = await LoadForChangeAsync(request.CalendarId, request.RowVersion, cancellationToken);
        var holiday = FindHoliday(rows, request.HolidayId);
        CheckHolidayIsNotPast(term, holiday.StartDate);
        var reason = request.Reason.Trim();
        if (reason.Length is 0 or > 500)
            throw Refuse("The reason must have 1 to 500 characters. Write why the holiday is called off.");
        var before = DaysOf(await LoadWeeklyAsync(cancellationToken), rows);
        holiday.CancelledAt = clock.Now;
        auditContext.Summary = reason;
        await KeepMakeUpDaysAsync(term, rows, before, cancellationToken);
        await FinishAsync(term, rows, cancellationToken);
    }

    public async Task PublishAsync(PublishCalendarRequest request, CancellationToken cancellationToken = default)
    {
        var (term, rows) = await LoadForChangeAsync(request.CalendarId, request.RowVersion, cancellationToken);
        if (term.PublishedAt is not null)
            throw Refuse("This calendar is published already. Change its dates instead.");
        var shown = DatesOf(rows);
        await UpdateRegistrationAsync(term, rows, cancellationToken);
        await CheckAsync(term, rows, cancellationToken);
        if (AcademicCalendarRule.Calculated.Any(type => shown.GetValueOrDefault(type) != DatesOf(rows)[type]))
            throw Refuse("The registration dates changed with the configuration parameters since they were last saved. Open the dates, save them again and check them before you publish (Q-34).");
        term.PublishedAt = clock.Now;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Works out the registration dates again, checks a published calendar as a whole, and saves everything at once.</summary>
    private async Task FinishAsync(AcademicTerm term, List<CalendarEvent> rows, CancellationToken cancellationToken)
    {
        await UpdateRegistrationAsync(term, rows, cancellationToken);
        if (term.PublishedAt is not null)
        {
            await CheckAsync(term, rows, cancellationToken);
            await MoveFeeDatesAsync(term.Id, rows, cancellationToken);
            await MoveFirstClassesAsync(term.Id, rows, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>FIN1: the open semester fees follow their date in the calendar. A due with a date of its own, of a student who came back later, keeps it.</summary>
    private async Task MoveFeeDatesAsync(int termId, List<CalendarEvent> rows, CancellationToken cancellationToken)
    {
        var before = await events.Query().AsNoTracking().Where(e => e.AcademicTermId == termId && e.EventType == CalendarEventType.SemesterFeeDue)
            .Select(e => (DateOnly?)e.EndDate).SingleOrDefaultAsync(cancellationToken);
        if (before is null || rows.SingleOrDefault(e => e.EventType == CalendarEventType.SemesterFeeDue)?.EndDate is not { } after || after == before)
            return;
        foreach (var registration in await registrations.Query().Include(r => r.SemesterFeeDue)
            .Where(r => r.AcademicTermId == termId && r.SemesterFeeDue!.Status == DueStatus.Open && r.SemesterFeeDue.DueDate == before).ToListAsync(cancellationToken))
            registration.SemesterFeeDue!.DueDate = after;
    }

    /// <summary>FR-ACA-11: weekly classes that begin with the teaching follow its start.</summary>
    private async Task MoveFirstClassesAsync(int termId, List<CalendarEvent> rows, CancellationToken cancellationToken)
    {
        var before = await events.Query().AsNoTracking().Where(e => e.AcademicTermId == termId && e.EventType == CalendarEventType.Teaching)
            .Select(e => (DateOnly?)e.StartDate).SingleOrDefaultAsync(cancellationToken);
        if (before is null || rows.SingleOrDefault(e => e.EventType == CalendarEventType.Teaching)?.StartDate is not { } after || after == before)
            return;
        await routine.MoveStartAsync(termId, before.Value, after, cancellationToken);
    }

    /// <summary>Q-35: a holiday on a make-up day moves the make-up days, and calling it off moves them back. The papers of that day move with FR-EXM-07.</summary>
    private async Task KeepMakeUpDaysAsync(AcademicTerm term, List<CalendarEvent> rows, WorkingDays before, CancellationToken cancellationToken)
    {
        if (rows.SingleOrDefault(e => e.EventType == CalendarEventType.MakeUpDays) is not { } row)
            return;
        var after = DaysOf(await LoadWeeklyAsync(cancellationToken), rows);
        var makeUp = AcademicCalendarRule.KeepMakeUpDays(new DayRange(row.StartDate, row.EndDate), before, after);
        await SetAsync(term, rows, CalendarEventType.MakeUpDays, makeUp, cancellationToken);
    }

    /// <summary>Nothing to work out before the Registrar has set the start of teaching (Q-34).</summary>
    private async Task UpdateRegistrationAsync(AcademicTerm term, List<CalendarEvent> rows, CancellationToken cancellationToken)
    {
        if (rows.SingleOrDefault(e => e.EventType == CalendarEventType.Teaching) is not { } teaching)
            return;
        var semester = AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo);
        var days = DaysOf(await LoadWeeklyAsync(cancellationToken), rows);
        var registration = AcademicCalendarRule.Registration(
                semester, teaching.StartDate, days, await LoadParametersAsync(semester.Start, cancellationToken))
            ?? throw new BusinessRuleException(AcademicCalendarRule.RegistrationRuleId, RegistrationProblem);
        foreach (var (type, range) in registration)
            await SetAsync(term, rows, type, range, cancellationToken);
    }

    private async Task CheckAsync(AcademicTerm term, List<CalendarEvent> rows, CancellationToken cancellationToken)
    {
        var semester = AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo);
        var problems = AcademicCalendarRule.FindProblems(
            semester, DatesOf(rows), DaysOf(await LoadWeeklyAsync(cancellationToken), rows), await LoadParametersAsync(semester.Start, cancellationToken));
        if (problems.Count > 0)
            throw Refuse(string.Join(" ", problems));
    }

    private async Task SetAsync(AcademicTerm term, List<CalendarEvent> rows, CalendarEventType type, DayRange range, CancellationToken cancellationToken)
    {
        if (rows.SingleOrDefault(e => e.EventType == type) is { } row)
        {
            if (term.PublishedAt is not null
                && AcademicCalendarRule.FindPastProblem(type, new DayRange(row.StartDate, row.EndDate), range, clock.Today) is { } past)
                throw Refuse(past);
            row.StartDate = range.Start;
            row.EndDate = range.End;
            return;
        }
        row = new CalendarEvent { AcademicTermId = term.Id, EventType = type, StartDate = range.Start, EndDate = range.End };
        await events.AddAsync(row, cancellationToken);
        rows.Add(row);
    }

    private async Task<(AcademicTerm Term, List<CalendarEvent> Rows)> LoadForChangeAsync(int id, string rowVersion, CancellationToken cancellationToken)
    {
        await access.RequireForAsync(Permissions.CalendarManage, null, cancellationToken);
        var term = await terms.Query().SingleOrDefaultAsync(t => t.Id == id, cancellationToken) ?? throw NotFound();
        if (Convert.ToBase64String(term.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        terms.Update(term); // before the dates are loaded, so that only the semester itself counts as changed
        return (term, await events.Query().Where(e => e.AcademicTermId == id).ToListAsync(cancellationToken));
    }

    private static CalendarEvent FindHoliday(List<CalendarEvent> rows, int id)
    {
        var holiday = rows.SingleOrDefault(e => e.Id == id && e.EventType == CalendarEventType.Holiday)
            ?? throw new NotFoundException("This holiday is not in the calendar. Open the calendar again.");
        return holiday.CancelledAt is null
            ? holiday
            : throw Refuse($"{holiday.Title} is called off already. Add it again if it takes place after all.");
    }

    /// <summary>Checks the name and the days of a new or changed holiday. Returns the name as it is stored.</summary>
    private static string CheckHoliday(AcademicTerm term, List<CalendarEvent> rows, int? holidayId, string name, DateOnly start, DateOnly end)
    {
        var title = name.Trim();
        var semester = AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo);
        if (title.Length is 0 or > 200)
            throw Refuse("The name of the holiday must have 1 to 200 characters. Enter it as people know it, for example Victory Day.");
        if (end < start)
            throw Refuse("The holiday ends before it starts. Correct one of the two dates.");
        if (!semester.Contains(start) || !semester.Contains(end))
            throw Refuse("The holiday does not lie in this semester. Enter the days of the other semester in its own calendar.");
        return rows.Any(e => e.Id != holidayId && e.EventType == CalendarEventType.Holiday && e.CancelledAt is null && e.StartDate == start
                && string.Equals(e.Title, title, StringComparison.OrdinalIgnoreCase))
            ? throw Refuse($"{title} is in the calendar already on that day. Nothing needs to be added.")
            : title;
    }

    private void CheckHolidayIsNotPast(AcademicTerm term, DateOnly start)
    {
        if (term.PublishedAt is not null && AcademicCalendarRule.FindPastHolidayProblem(start, clock.Today) is { } past)
            throw Refuse(past);
    }

    private async Task<List<WeeklyHolidayRange>> LoadWeeklyAsync(CancellationToken cancellationToken) =>
        [.. (await weeklyHolidays.Query().AsNoTracking().ToListAsync(cancellationToken))
            .Select(w => new WeeklyHolidayRange(w.DayOfWeek, w.EffectiveFrom, w.EffectiveTo))];

    private async Task<CalendarParameters> LoadParametersAsync(DateOnly semesterStart, CancellationToken cancellationToken)
    {
        return new CalendarParameters(
            await ReadAsync(ParameterCodes.RegistrationDays), await ReadAsync(ParameterCodes.LateRegistrationDays),
            await ReadAsync(ParameterCodes.LastRegistrationDay), await ReadAsync(ParameterCodes.MakeUpDaysMin),
            await ReadAsync(ParameterCodes.MakeUpDaysMax), await ReadAsync(ParameterCodes.ResultSubmissionDays));

        Task<int> ReadAsync(string code) => parameters.GetIntAsync(code, null, semesterStart, cancellationToken);
    }

    private const string RegistrationProblem =
        "The registration dates cannot be worked out: they do not fit between the start of teaching and the end of the semester. Set a start of teaching in this semester that leaves enough working days. If it is right, correct the configuration parameters of BR-09: the registration and the late registration need at least 1 day each, and the last registration day must not come before the late registration ends.";

    private static WorkingDays DaysOf(List<WeeklyHolidayRange> weekly, List<CalendarEvent> rows) => new(
        weekly, [.. rows.Where(e => e.EventType == CalendarEventType.Holiday && e.CancelledAt is null).Select(e => new DayRange(e.StartDate, e.EndDate))]);

    private static Dictionary<CalendarEventType, DayRange> DatesOf(List<CalendarEvent> rows) =>
        rows.Where(e => e.EventType != CalendarEventType.Holiday).ToDictionary(e => e.EventType, e => new DayRange(e.StartDate, e.EndDate));

    private static BusinessRuleException Refuse(string message) => new(AcademicCalendarRule.RuleId, message);

    private static NotFoundException NotFound() => new("This calendar does not exist. Choose one from the list.");
}
