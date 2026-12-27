namespace UA.Facade.DTO.Academics;

public sealed record EquivalenceSearchRequest(int? DepartmentId, string? Status, int PageNumber);

/// <summary>One equivalence table in the list.</summary>
/// <param name="TableNo">1, 2, 3 ... for the same two curriculum versions; a correction is a new table.</param>
/// <param name="MayEdit">It is a draft, and the user writes the tables of the department.</param>
public sealed record EquivalenceListItemDto(
    int Id, string DepartmentCode, string ProgramCode, int OldVersionNo, int NewVersionNo, int TableNo, string Status, string? ReferenceNo,
    bool MayEdit);

/// <summary>An equivalence table from an older curriculum version to a newer one (FR-ACA-04).</summary>
/// <param name="ReplacesTableNo">The table that this one corrects.</param>
/// <param name="OpenProblem">What must be decided before the approval; null when nothing is open.</param>
/// <param name="NewCourses">The courses of the newer version, to choose from.</param>
/// <param name="RowVersion">A change names it, so that two windows do not overwrite each other.</param>
public sealed record EquivalenceDto(
    int Id, string DepartmentCode, string ProgramCode, string ProgramName, int OldVersionNo, int NewVersionNo, int TableNo, string Status,
    int? ReplacesTableNo, string? ReferenceNo, DateOnly? DecisionDate, DateTimeOffset? ApprovedAt,
    IReadOnlyList<EquivalenceLineDto> Lines, IReadOnlyList<OptionDto> NewCourses, string? OpenProblem,
    bool CanEdit, bool CanApprove, bool CanWithdraw, bool CanCorrect, string RowVersion);

/// <summary>One course of the older version and what replaces it.</summary>
/// <param name="IsDecided">False while nobody has chosen; then the course has no line in the table.</param>
/// <param name="NewLineId">Null with <paramref name="IsDecided"/>: no equivalent, so it is examined in its old form.</param>
public sealed record EquivalenceLineDto(
    int OldLineId, string OldCode, string OldTitle, decimal OldCredits, int YearNo, int SemesterNo, bool IsDecided,
    int? NewLineId, string? NewCode, string? NewTitle, decimal? NewCredits);

/// <summary>Two curriculum versions that can have a table and have no draft of one.</summary>
public sealed record EquivalencePairDto(int OldVersionId, int NewVersionId, string Name);

public sealed record CreateEquivalenceRequest(int OldVersionId, int NewVersionId);

/// <summary>Saves the whole table. An old course that is not named becomes open again.</summary>
public sealed record SaveEquivalenceRequest(int Id, string RowVersion, IReadOnlyList<EquivalenceChoice> Choices);

/// <param name="NewLineId">Null: no equivalent.</param>
public sealed record EquivalenceChoice(int OldLineId, int? NewLineId);

public sealed record ApproveEquivalenceRequest(int Id, string RowVersion, string ReferenceNo);

/// <param name="Reason">Kept in the audit log.</param>
public sealed record WithdrawEquivalenceRequest(int Id, string RowVersion, string Reason);
