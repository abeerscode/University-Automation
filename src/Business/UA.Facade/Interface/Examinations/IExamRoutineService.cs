using UA.Facade.DTO.Examinations;

namespace UA.Facade.Interface.Examinations;

/// <summary>FR-EXM-06, BR-29: the routine of an examination. The examination office prepares it, the Controller publishes it, the departments read it.</summary>
public interface IExamRoutineService
{
    Task<ExamRoutineDto> GetAsync(int examEventId, CancellationToken cancellationToken = default);

    /// <summary>Gives the papers their days and times.</summary>
    Task<PlanResultDto> PlanAsync(PlanRoutineRequest request, CancellationToken cancellationToken = default);

    Task MoveAsync(MovePaperRequest request, CancellationToken cancellationToken = default);

    /// <summary>Two papers change places.</summary>
    Task SwapAsync(int examEventId, int examCourseId, int otherId, string rowVersion, CancellationToken cancellationToken = default);

    /// <summary>Shows the routine to the departments and tells the students and teachers.</summary>
    Task PublishAsync(int examEventId, string rowVersion, CancellationToken cancellationToken = default);
}
