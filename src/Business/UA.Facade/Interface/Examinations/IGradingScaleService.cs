using UA.Facade.DTO.Examinations;

namespace UA.Facade.Interface.Examinations;

/// <summary>The grading scale of each department (FR-EXM-26, BR-18), kept by the Controller. A saved version never changes.</summary>
public interface IGradingScaleService
{
    Task<IReadOnlyList<GradingScaleDto>> ListAsync(CancellationToken cancellationToken = default);

    /// <returns>The first day of the new version.</returns>
    Task<DateOnly> ChangeAsync(ChangeGradingScaleRequest request, CancellationToken cancellationToken = default);
}
