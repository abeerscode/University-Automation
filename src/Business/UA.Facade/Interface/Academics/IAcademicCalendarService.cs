using UA.Facade.DTO.Academics;

namespace UA.Facade.Interface.Academics;

/// <summary>The academic calendar, the only source of dates for every module (FR-ACA-05, SR-05).</summary>
/// <remarks>Every method throws <see cref="Framework.Exceptions.AccessDeniedException"/> for a user who may not set the calendar.</remarks>
public interface IAcademicCalendarService
{
    /// <summary>All semesters with a calendar, the latest first.</summary>
    Task<IReadOnlyList<CalendarListItemDto>> ListAsync(CancellationToken cancellationToken = default);

    /// <exception cref="Framework.Exceptions.NotFoundException">There is no such calendar.</exception>
    Task<AcademicCalendarDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Starts the calendar of a semester as a draft, with the registration dates of BR-09. Returns its ID.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The semester has a calendar already.</exception>
    Task<int> CreateAsync(CreateCalendarRequest request, CancellationToken cancellationToken = default);

    /// <summary>Saves the dates and works out the registration dates again.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">An end is before its start; or, once published, a date is missing, out of order or past.</exception>
    /// <exception cref="Framework.Exceptions.ConcurrencyException">Someone changed the calendar in the meantime.</exception>
    Task SaveDatesAsync(SaveCalendarDatesRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds a holiday and moves the registration dates that it touches.</summary>
    Task AddHolidayAsync(AddHolidayRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes the name or the days of a holiday. In a published calendar a day that has passed stays as it was.</summary>
    Task ChangeHolidayAsync(ChangeHolidayRequest request, CancellationToken cancellationToken = default);

    /// <summary>Calls a holiday off; it stays in the calendar as called off. The registration dates move with it.</summary>
    Task CallOffHolidayAsync(CallOffHolidayRequest request, CancellationToken cancellationToken = default);

    /// <summary>Publishes a complete calendar: from then on it drives the dates of every module.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">A date is missing or out of order.</exception>
    Task PublishAsync(PublishCalendarRequest request, CancellationToken cancellationToken = default);
}
