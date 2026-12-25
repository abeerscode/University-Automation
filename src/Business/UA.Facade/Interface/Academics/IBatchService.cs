using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Facade.Interface.Academics;

/// <summary>
/// The batches and their home sections (FR-ACA-06, BR-03, BR-05). A batch takes the seats, the section size and the curriculum
/// version in force for its year when it is made, and keeps them.
/// </summary>
/// <remarks>Every method throws <see cref="Framework.Exceptions.AccessDeniedException"/> outside the user's departments.</remarks>
public interface IBatchService
{
    Task<PagedResult<BatchListItemDto>> SearchAsync(BatchSearchRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Framework.Exceptions.NotFoundException">There is no such batch.</exception>
    Task<BatchDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>What <see cref="CreateAsync"/> would make for every program, for the Registrar to check first.</summary>
    Task<IReadOnlyList<BatchPlanDto>> GetPlanAsync(int admissionYear, CancellationToken cancellationToken = default);

    /// <summary>Makes the batch of every program that has none yet and can have one. Returns how many were made.</summary>
    /// <param name="admissionYear">This year or the next.</param>
    /// <param name="stamps">Those of the plan that the Registrar checked.</param>
    /// <param name="cancellationToken">Ends the queries.</param>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The year is wrong, the values changed, or no batch can be made.</exception>
    /// <exception cref="Framework.Exceptions.ConcurrencyException">A curriculum or a parameter changed at the same moment.</exception>
    Task<int> CreateAsync(int admissionYear, IReadOnlyCollection<string> stamps, CancellationToken cancellationToken = default);
}

/// <summary>For the background job: makes the batches of the year in January, when the Registrar has not done it (FR-ACA-06).</summary>
public interface IYearlyBatchService
{
    /// <summary>Safe to repeat: a batch that exists stays as it is.</summary>
    Task<YearlyBatchResult> CreateDueAsync(CancellationToken cancellationToken = default);
}

/// <param name="Problems">The programs without a batch, with the reason.</param>
public sealed record YearlyBatchResult(int Made, IReadOnlyList<string> Problems);
