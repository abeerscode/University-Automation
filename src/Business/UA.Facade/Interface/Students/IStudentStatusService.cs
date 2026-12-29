using UA.Facade.DTO.Students;

namespace UA.Facade.Interface.Students;

/// <summary>
/// The statuses of BR-44 (FR-STU-03). Every entry needs a paper decision of the type STAT, and only the Registrar makes it, or the
/// Controller for Graduated. Nothing is changed or deleted: a wrong entry gets a new one (BR-42). The student is told about each new
/// status (Section 12.2).
/// </summary>
/// <remarks>
/// Readmission, return, withdrawal, graduation and conferment are steps of their own, which check more than the decision
/// (FR-STU-07, FR-STU-10 to FR-STU-12, FR-STU-20, FR-STU-21).
/// </remarks>
public interface IStudentStatusService
{
    Task<StudentStatusFormDto> GetFormAsync(string studentId, CancellationToken cancellationToken = default);

    Task ChangeAsync(StudentStatusRequest request, CancellationToken cancellationToken = default);

    /// <summary>Another date, end of a suspension or expected return; for the first entry of a migrated student also another status.</summary>
    Task CorrectAsync(CorrectStudentStatusRequest request, CancellationToken cancellationToken = default);

    /// <summary>The earlier status holds again from the day of the wrong one.</summary>
    Task TakeBackAsync(TakeBackStatusRequest request, CancellationToken cancellationToken = default);
}
