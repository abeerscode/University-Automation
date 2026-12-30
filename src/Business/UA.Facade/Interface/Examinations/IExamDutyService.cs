using UA.Facade.DTO.Examinations;

namespace UA.Facade.Interface.Examinations;

/// <summary>
/// Setters, examiners and tabulators (FR-EXM-03, BR-31, BR-32, BR-43). Only the chairman of the committee assigns them, and each person sees only the own
/// duty.
/// </summary>
public interface IExamDutyService
{
    /// <summary>The form for one duty.</summary>
    /// <param name="examCourseId">Null for a tabulator.</param>
    Task<DutyFormDto> GetFormAsync(int committeeId, int? examCourseId, string type, CancellationToken cancellationToken = default);

    Task AssignAsync(AssignDutyRequest request, CancellationToken cancellationToken = default);

    /// <summary>Names the course teachers as setters and first examiners wherever these seats are free.</summary>
    /// <returns>How many duties were assigned.</returns>
    Task<int> AssignCourseTeachersAsync(int committeeId, string rowVersion, CancellationToken cancellationToken = default);

    Task EndAsync(int committeeId, string rowVersion, int dutyId, string reason, CancellationToken cancellationToken = default);

    /// <summary>Takes over the courses that were offered, divided or cancelled since the last time.</summary>
    Task RefreshCoursesAsync(int committeeId, string rowVersion, CancellationToken cancellationToken = default);

    /// <summary>The current duties and committee seats of the user. Needs no permission: it is about the person alone.</summary>
    Task<IReadOnlyList<MyExamDutyDto>> GetMineAsync(CancellationToken cancellationToken = default);
}
