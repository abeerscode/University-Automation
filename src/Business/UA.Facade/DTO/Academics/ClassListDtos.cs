using UA.Framework.Common;

namespace UA.Facade.DTO.Academics;

/// <summary>An offering that the signed-in teacher teaches (FR-FAC-07).</summary>
/// <param name="HasClasses">It has weekly classes with attendance.</param>
public sealed record MyOfferingDto(int OfferingId, string Code, string Title, string Type, decimal Credits, string Class, int Students, bool HasClasses);

public sealed record MyOfferingsDto(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, IReadOnlyList<MyOfferingDto> Offerings);

/// <param name="Registration">The state of the registration: Provisional, Submitted or Confirmed.</param>
public sealed record ClassListStudentDto(string StudentId, string Name, string Registration, bool HasPhoto);

/// <summary>The regular students of an offering (FR-ACA-17, FR-FAC-07).</summary>
/// <param name="IsFinal">The last registration day is over, so only confirmed registrations are left.</param>
/// <param name="IsOwn">The user teaches the offering.</param>
public sealed record ClassListDto(
    int OfferingId, int TermId, int CalendarYear, int SemesterNo, string Code, string Title, string Class, IReadOnlyList<string> Teachers, bool IsFinal, PagedResult<ClassListStudentDto> Students, bool IsOwn,
    bool CanExport);
