namespace UA.Facade.DTO.Academics;

/// <summary>The three kinds of line that FR-ACA-03 adds to a curriculum version.</summary>
public enum OutcomeKind
{
    /// <summary>A program educational objective, PEO1, PEO2 ...</summary>
    Objective,

    /// <summary>A program outcome, PO1, PO2 ...</summary>
    ProgramOutcome,

    /// <summary>A course outcome, CO1, CO2 ... of one course.</summary>
    CourseOutcome
}

/// <summary>The curriculum version that the objectives and outcomes belong to.</summary>
/// <param name="RemovesForGood">True for a draft, whose lines are removed; later a line is only switched off (BR-42).</param>
/// <param name="RowVersion">Every change names it, so that two windows do not overwrite each other.</param>
public sealed record OutcomeVersionDto(
    int Id, string ProgramCode, string ProgramName, string DepartmentCode, int VersionNo, string Status, bool CanEdit,
    bool RemovesForGood, string RowVersion);

/// <summary>The objectives and outcomes of one curriculum version (FR-ACA-03).</summary>
public sealed record VersionOutcomesDto(
    OutcomeVersionDto Version, IReadOnlyList<OutcomeLineDto> Objectives, IReadOnlyList<OutcomeLineDto> ProgramOutcomes,
    IReadOnlyList<CourseOutcomeCountDto> Courses, int NextObjectiveNo, int NextProgramOutcomeNo);

/// <param name="Title">Only a program outcome has a title.</param>
public sealed record OutcomeLineDto(int Id, int Number, string? Title, string? Description, bool IsActive);

/// <param name="OutcomeCount">The active course outcomes.</param>
/// <param name="UnmappedCount">Those of them that support no active program outcome yet.</param>
public sealed record CourseOutcomeCountDto(
    int LineId, string CourseCode, string Title, int YearNo, int SemesterNo, int OutcomeCount, int UnmappedCount);

/// <summary>The course outcomes of one course and the program outcomes they can support.</summary>
/// <param name="ProgramOutcomes">The active ones of the version.</param>
public sealed record CourseOutcomesDto(
    OutcomeVersionDto Version, int LineId, string CourseCode, string Title, int YearNo, int SemesterNo,
    IReadOnlyList<OutcomeLineDto> ProgramOutcomes, IReadOnlyList<CourseOutcomeDto> Outcomes, int NextNumber);

/// <param name="Strengths">The strength, 1 to 3, for the ID of each active program outcome that this one supports.</param>
public sealed record CourseOutcomeDto(int Id, int Number, string Description, bool IsActive, IReadOnlyDictionary<int, int> Strengths);

/// <param name="Id">Null to add one.</param>
public sealed record SaveObjectiveRequest(int VersionId, string RowVersion, int? Id, int Number, string Description);

/// <param name="Id">Null to add one.</param>
public sealed record SaveProgramOutcomeRequest(int VersionId, string RowVersion, int? Id, int Number, string Title, string? Description);

/// <param name="LineId">The course in the version.</param>
/// <param name="Id">Null to add one.</param>
/// <param name="Mappings">Every program outcome that it supports; one that is missing here is no longer mapped.</param>
public sealed record SaveCourseOutcomeRequest(
    int VersionId, string RowVersion, int LineId, int? Id, int Number, string Description, IReadOnlyList<OutcomeMapping> Mappings);

/// <param name="Strength">1 to 3.</param>
public sealed record OutcomeMapping(int ProgramOutcomeId, int Strength);

/// <summary>Names one line, to remove it, switch it off or switch it on again.</summary>
/// <param name="Reason">Why it is switched off; needed only then, and kept in the audit log.</param>
public sealed record OutcomeLineRequest(int VersionId, string RowVersion, OutcomeKind Kind, int Id, string? Reason = null);
