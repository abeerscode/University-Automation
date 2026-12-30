using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;

namespace UA.Facade.DTO.Examinations;

/// <summary>The courses that a teacher marks in one semester (FR-EXM-12, FR-FAC-07).</summary>
public sealed record MyMarkingDto(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, IReadOnlyList<MarkingOfferingDto> Offerings);

/// <param name="Tests">Assessments that are there already.</param>
/// <param name="Missing">Marks that are still to be entered in them.</param>
public sealed record MarkingOfferingDto(int OfferingId, string Code, string Title, string Type, string Class, int Students, int Tests, int Missing);

/// <summary>One test, or one part that is marked as a whole.</summary>
/// <param name="Id">Null for a whole part without a mark.</param>
/// <param name="Part">The mark component.</param>
/// <param name="Name">For example "Class test 2".</param>
/// <param name="HeldOn">Of a test; null for a whole part.</param>
/// <param name="ShowUntil">BR-13: the students see the result within 2 weeks.</param>
/// <param name="MayChange">The test can be changed.</param>
/// <param name="MayTakeOut">It was entered by mistake and has no mark.</param>
/// <param name="CannotEnter">Why no mark can be entered now, or null.</param>
public sealed record AssessmentDto(
    int? Id, string Part, string Name, string Kind, int No, DateOnly? HeldOn, DateOnly? ShowUntil, decimal MaxMarks, int Entered, bool MayChange, bool MayTakeOut, string? CannotEnter, string RowVersion);

/// <param name="HasTests">Made of tests; otherwise marked as a whole.</param>
/// <param name="Held">How many tests the course has; 1 for a part marked as a whole.</param>
/// <param name="Counted">How many of them count.</param>
public sealed record MarkingPartDto(string Part, string Name, decimal MaxMarks, bool HasTests, int Held, int Counted, bool MayAddTest, string? CannotEnter, IReadOnlyList<AssessmentDto> Assessments);

public sealed record MarkCellDto(decimal? Marks, bool IsAbsent, bool IsMakeUp);

/// <param name="Cells">By assessment, in the order of the parts; null where nothing is entered.</param>
/// <param name="PartMarks">By part; null while a mark is missing.</param>
public sealed record MarkingRowDto(string StudentId, string Name, IReadOnlyList<MarkCellDto?> Cells, IReadOnlyList<decimal?> PartMarks);

public sealed record MarkingCourseDto(
    int OfferingId, int TermId, int CalendarYear, int SemesterNo, string Code, string Title, string Class, IReadOnlyList<MarkingPartDto> Parts, IReadOnlyList<MarkingRowDto> Rows, string? Locked);

/// <param name="MakeUp">Requested, Approved or Refused, when the student asked for a make-up test; or null.</param>
public sealed record MarkSheetRowDto(string StudentId, string Name, decimal? Marks, bool IsAbsent, string? MakeUp, bool IsMakeUp);

public sealed record MarkSheetDto(int OfferingId, string Code, string Title, string Class, AssessmentDto Assessment, IReadOnlyList<MarkSheetRowDto> Students);

/// <param name="Part">The mark component.</param>
/// <param name="AssessmentId">Null for a whole part without a mark.</param>
public sealed record AssessmentKey(int OfferingId, string Part, int? AssessmentId);

public sealed record MarkEntry(string StudentId, decimal? Marks, bool IsAbsent);

public sealed record SaveMarksRequest(AssessmentKey Key, string RowVersion, IReadOnlyCollection<MarkEntry> Marks);

/// <param name="AssessmentId">Null for a new test.</param>
public sealed record SaveTestRequest(int OfferingId, int? AssessmentId, string RowVersion, string Kind, DateOnly HeldOn, decimal MaxMarks);

public sealed record MarkImportProblemDto(int RowNo, string Column, string? Value, string Message);

/// <param name="Problems">When there is one, nothing was saved.</param>
public sealed record MarkImportDto(int Saved, IReadOnlyList<MarkImportProblemDto> Problems);

/// <summary>What a student sees of the own in-course marks (UR-10).</summary>
public sealed record MyMarksDto(IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, IReadOnlyList<MyCourseMarksDto> Courses);

public sealed record MyCourseMarksDto(string Code, string Title, IReadOnlyList<MyPartMarksDto> Parts);

/// <param name="Marks">On the scale of the part; null while a mark is missing.</param>
public sealed record MyPartMarksDto(string Name, decimal MaxMarks, bool HasTests, int Held, int Counted, decimal? Marks, IReadOnlyList<MyTestMarkDto> Tests);

/// <param name="Mark">Null while nothing is entered.</param>
public sealed record MyTestMarkDto(string Name, DateOnly? HeldOn, decimal MaxMarks, MarkCellDto? Mark);

/// <summary>A request for a make-up test (BR-16).</summary>
/// <param name="Status">Requested, Approved or Refused.</param>
/// <param name="FinalStarts">The first day of the examination period: the test is held before it.</param>
public sealed record MakeUpTestDto(
    int Id, string StudentId, string Name, string Class, string CourseCode, string CourseTitle, string Test, DateOnly? HeldOn, string Cause, bool HasEvidence, string Status, string RequestedBy,
    DateTimeOffset RequestedAt, string? DecidedBy, DateTimeOffset? DecidedAt, string? Reason, string? ApprovalReference, bool IsMarked, DateOnly? FinalStarts, bool MayDecide, string RowVersion);

/// <summary>A test that a student missed and that can be made up.</summary>
public sealed record MissedTestDto(int AssessmentId, string CourseCode, string CourseTitle, string Test, DateOnly? HeldOn);

public sealed record MissedTestsDto(string StudentId, string Name, IReadOnlyList<MissedTestDto> Tests);

/// <param name="Evidence">For example the medical certificate; may be null.</param>
public sealed record RequestMakeUpRequest(string StudentId, int AssessmentId, string Cause, FileUpload? Evidence);
