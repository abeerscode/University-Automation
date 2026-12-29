namespace UA.Facade.DTO.Students;

/// <summary>What the pages of the status need (FR-STU-03). Status names are those of BR-44, for example "StudentshipCancelled".</summary>
/// <param name="Since">The day the status in force began.</param>
/// <param name="Next">The statuses that a paper decision alone can start now.</param>
/// <param name="Correctable">The entries that this user may correct, the newest first.</param>
/// <param name="TakeBack">Null when this user cannot take back the last status.</param>
public sealed record StudentStatusFormDto(
    string StudentId, string RowVersion, string Name, string Status, DateOnly Since, IReadOnlyList<string> Next, IReadOnlyList<StatusEntryDto> Correctable,
    StatusTakeBackDto? TakeBack);

/// <summary>An entry of the status history.</summary>
/// <param name="MayChangeStatus">The status itself can be corrected too: the first one of a migrated student without a later entry.</param>
public sealed record StatusEntryDto(
    int Id, string Status, DateOnly EffectiveDate, DateOnly? SuspendedUntil, int? ReturnYear, int? ReturnSemester, bool MayChangeStatus);

/// <summary>What taking back the last status does.</summary>
/// <param name="FreeSections">Empty when the student keeps the section. Otherwise it is full by now, and one of these is needed (BR-03).</param>
public sealed record StatusTakeBackDto(string Wrong, DateOnly WrongSince, string Restored, bool NeedsSection, IReadOnlyList<SectionSeatsDto> FreeSections);

/// <param name="Students">How many students hold a seat now.</param>
/// <param name="Limit">The capacity with the tolerance of BR-03.</param>
public sealed record SectionSeatsDto(int Id, string Name, int Students, int Limit)
{
    public bool IsFull => Students >= Limit;
}

/// <summary>The student and the version that the user saw, with the paper decision (BR-41).</summary>
public sealed record StudentDecisionRequest(string StudentId, string RowVersion, string ApprovalReferenceNo, string Reason);

/// <param name="Status">A name of BR-44.</param>
/// <param name="SuspendedUntil">Only for Suspended.</param>
/// <param name="ReturnYear">With <paramref name="ReturnSemester"/>, for Suspended and AwaitingReadmission.</param>
public sealed record StudentStatusRequest(
    StudentDecisionRequest Decision, string Status, DateOnly EffectiveDate, DateOnly? SuspendedUntil, int? ReturnYear, int? ReturnSemester);

public sealed record CorrectStudentStatusRequest(int EntryId, StudentStatusRequest Right);

/// <param name="SectionId">Only when the old section is full by now; with the approval of the Chairman (type SECT) for it.</param>
public sealed record TakeBackStatusRequest(StudentDecisionRequest Decision, int? SectionId, string? SectionApprovalReferenceNo);

/// <summary>What the pages of a section change need (FR-STU-06).</summary>
/// <param name="Since">The first day in the present section.</param>
/// <param name="Others">The other sections of the batch. Empty when the student holds no seat.</param>
/// <param name="Correctable">The section changes whose date can be corrected, the newest first.</param>
public sealed record StudentSectionFormDto(
    string StudentId, string RowVersion, string Name, int Batch, string Section, DateOnly Since, IReadOnlyList<SectionSeatsDto> Others,
    IReadOnlyList<PlacementEntryDto> Correctable);

public sealed record PlacementEntryDto(int Id, string Section, DateOnly StartDate);

public sealed record ChangeSectionRequest(StudentDecisionRequest Decision, int SectionId, DateOnly StartDate);

public sealed record CorrectSectionDateRequest(StudentDecisionRequest Decision, int EntryId, DateOnly StartDate);
