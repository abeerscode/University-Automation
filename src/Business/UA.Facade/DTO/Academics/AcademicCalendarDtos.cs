namespace UA.Facade.DTO.Academics;

/// <summary>One semester in the list of calendars.</summary>
public sealed record CalendarListItemDto(
    int Id, int CalendarYear, int SemesterNo, bool IsPublished, DateOnly? TeachingStart, DateOnly? TeachingEnd,
    DateOnly? ExaminationStart, DateOnly? ExaminationEnd);

/// <summary>The calendar of one semester (FR-ACA-05).</summary>
/// <param name="Dates">The dates the Registrar sets, in the order of the semester; those not set yet are empty.</param>
/// <param name="RegistrationDates">The dates that BR-09 gives, as last saved.</param>
/// <param name="WeeklyHolidays">The days of the week without classes, in this semester.</param>
/// <param name="TeachingWorkingDays">Working days between the start and the end of teaching; null while they are not set.</param>
/// <param name="Problems">What must be corrected before the calendar can be published, or in a published one.</param>
/// <param name="RowVersion">A change names it, so that two windows do not overwrite each other.</param>
public sealed record AcademicCalendarDto(
    int Id, int CalendarYear, int SemesterNo, DateOnly SemesterStart, DateOnly SemesterEnd, DateTimeOffset? PublishedAt,
    IReadOnlyList<CalendarDateDto> Dates, IReadOnlyList<CalendarDateDto> RegistrationDates, IReadOnlyList<HolidayDto> Holidays,
    IReadOnlyList<DayOfWeek> WeeklyHolidays, int? TeachingWorkingDays, IReadOnlyList<string> Problems, string RowVersion);

/// <param name="Type">A name of the calendar event types, for example Teaching.</param>
/// <param name="IsSingleDay">The start and the end are the same day.</param>
public sealed record CalendarDateDto(string Type, bool IsSingleDay, DateOnly? Start, DateOnly? End);

/// <param name="CanChange">Not called off, and not over in a published calendar.</param>
/// <param name="CanCallOff">Not called off, and not started in a published calendar.</param>
public sealed record HolidayDto(int Id, string Title, DateOnly Start, DateOnly End, DateTimeOffset? CalledOffAt, bool CanChange, bool CanCallOff);

public sealed record CreateCalendarRequest(int CalendarYear, int SemesterNo);

/// <summary>Saves the dates that the Registrar sets. A draft may leave dates empty that were never set.</summary>
public sealed record SaveCalendarDatesRequest(int CalendarId, string RowVersion, IReadOnlyList<CalendarDateInput> Dates);

/// <param name="End">Ignored for a single day.</param>
public sealed record CalendarDateInput(string Type, DateOnly? Start, DateOnly? End);

public sealed record AddHolidayRequest(int CalendarId, string RowVersion, string Title, DateOnly Start, DateOnly End);

/// <summary>Moves a holiday, or lets it end earlier or later.</summary>
public sealed record ChangeHolidayRequest(int CalendarId, string RowVersion, int HolidayId, string Title, DateOnly Start, DateOnly End);

/// <param name="Reason">Kept in the audit log.</param>
public sealed record CallOffHolidayRequest(int CalendarId, string RowVersion, int HolidayId, string Reason);

public sealed record PublishCalendarRequest(int CalendarId, string RowVersion);
