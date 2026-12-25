using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Facade.Interface.Academics;

/// <summary>
/// The course equivalences between curriculum versions (FR-ACA-04, UR-23). The Coordinator writes a table, the Chairman
/// approves it with a reference. An approved table never changes: a correction is a new table that replaces it.
/// </summary>
/// <remarks>Every method throws <see cref="Framework.Exceptions.AccessDeniedException"/> outside the user's departments.</remarks>
public interface IEquivalenceService
{
    Task<PagedResult<EquivalenceListItemDto>> SearchAsync(EquivalenceSearchRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Framework.Exceptions.NotFoundException">There is no such table.</exception>
    Task<EquivalenceDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The pairs of approved versions for which the user may start a table.</summary>
    Task<IReadOnlyList<EquivalencePairDto>> GetPairsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a draft: as a copy of the approved table of the pair, which it will replace, or else with the courses that kept
    /// their code. Returns its ID.
    /// </summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The versions do not fit, or the pair has a draft already.</exception>
    Task<int> CreateAsync(CreateEquivalenceRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Framework.Exceptions.BusinessRuleException">It is no draft, or a course is not of the right version.</exception>
    /// <exception cref="Framework.Exceptions.ConcurrencyException">Someone changed the table in the meantime.</exception>
    Task SaveAsync(SaveEquivalenceRequest request, CancellationToken cancellationToken = default);

    /// <summary>Approves a complete draft; the approved table before it becomes superseded.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">A course is open, the user wrote the table (BR-43), or the reference does not fit (BR-41).</exception>
    Task ApproveAsync(ApproveEquivalenceRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gives up a draft. It stays readable.</summary>
    Task WithdrawAsync(WithdrawEquivalenceRequest request, CancellationToken cancellationToken = default);
}
