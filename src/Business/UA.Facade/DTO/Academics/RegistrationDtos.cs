using UA.Facade.DTO.Finance;
using UA.Framework.Common;

namespace UA.Facade.DTO.Academics;

/// <param name="Open">Days 1 to 5 (BR-09).</param>
/// <param name="Late">Days 6 to 10, with the late fine.</param>
/// <param name="LastDay">The last day on which a registration is confirmed.</param>
/// <param name="Phase">Ahead, Open, Late, PaymentOnly or Closed, on the present day.</param>
public sealed record RegistrationWindowDto(DateOnly OpenFrom, DateOnly OpenTo, DateOnly LateFrom, DateOnly LateTo, DateOnly LastDay, string Phase);

/// <param name="Section">The name of the section; needs a batch to say something.</param>
/// <param name="State">One of <see cref="RegistrationListItemDto.State"/>; null for all.</param>
/// <param name="Text">A part of the student ID or the name.</param>
public sealed record RegistrationSearchRequest(
    int? TermId, int? DepartmentId = null, int? AdmissionYear = null, string? Section = null, string? State = null, string? Text = null, int PageNumber = 1);

/// <param name="Id">Null for a student without a registration.</param>
/// <param name="State">Provisional, Submitted, Confirmed, Cancelled, Unregistered (after the last registration day, FR-ACA-09) or NotOpened.</param>
/// <param name="Courses">Those that count now.</param>
public sealed record RegistrationListItemDto(
    int? Id, string StudentId, string StudentName, string ProgramCode, int AdmissionYear, string SectionName, string State, int Courses, DateTimeOffset? SubmittedAt,
    bool IsLate, DateTimeOffset? ConfirmedAt);

/// <param name="Window">Null when the calendar of the semester has no registration dates.</param>
/// <param name="Counts">How many students are in each state, with every filter but the state.</param>
/// <param name="Opening">For who may start it, while it waits, runs or has something to say.</param>
/// <param name="MayOpen">The user may start the opening again, and it can still do something.</param>
public sealed record RegistrationPageDto(
    IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, RegistrationWindowDto? Window, IReadOnlyDictionary<string, int> Counts,
    PagedResult<RegistrationListItemDto> Registrations, bool MayOpen, bool CanExport, OpeningJobDto? Opening = null);

/// <summary>The newest opening of the registrations (SR-15).</summary>
/// <param name="Status">Queued, Running, Completed or Failed.</param>
/// <param name="Message">The sections that got nothing, with the reason.</param>
public sealed record OpeningJobDto(string Status, int Percentage, DateTimeOffset AskedAt, string? Message);

/// <param name="RemovedAt">Set when the course no longer belongs to the registration.</param>
public sealed record RegisteredCourseDto(string Code, string Title, string Type, decimal Credits, DateTimeOffset? RemovedAt, string? RemovalReason);

/// <param name="WaitsFor">What a submitted registration still waits for; null when nothing.</param>
public sealed record RegistrationDto(
    int Id, int TermId, int CalendarYear, int TermSemesterNo, string StudentId, string StudentName, string ProgramCode, int AdmissionYear, string SectionName,
    int? YearNo, int? SemesterNo, string State, DateTimeOffset? SubmittedAt, bool IsLate, DateTimeOffset? ConfirmedAt, DateTimeOffset? CancelledAt, string? CancellationReason,
    string? WaitsFor, IReadOnlyList<RegisteredCourseDto> Courses);

/// <summary>What a student sees of the present semester (UR-07, UR-08, UR-11).</summary>
/// <param name="Window">Null when the semester has no published calendar.</param>
/// <param name="State">As in <see cref="RegistrationListItemDto"/>.</param>
/// <param name="Dues">Those of this registration, also when they are settled.</param>
/// <param name="Blocking">Overdue dues from before, which must be paid first.</param>
/// <param name="LateFine">What a submission now adds; null when it is not late.</param>
/// <param name="CannotSubmit">Why the student cannot submit now; null when the button works.</param>
public sealed record MyRegistrationDto(
    int CalendarYear, int TermSemesterNo, RegistrationWindowDto? Window, int? YearNo, int? SemesterNo, string SectionName, string State, DateTimeOffset? SubmittedAt, bool IsLate,
    DateTimeOffset? ConfirmedAt, IReadOnlyList<RegisteredCourseDto> Courses, IReadOnlyList<DueDto> Dues, IReadOnlyList<DueDto> Blocking, decimal? LateFine, string? CannotSubmit);
