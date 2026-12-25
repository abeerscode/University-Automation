using UA.Facade.DTO.Administration;

namespace UA.Facade.Interface.Administration;

/// <summary>
/// The configuration area for the parameters of Section 13 (FR-SEC-08, SR-03). Each parameter has one role that changes it.
/// A change is a new version that starts with the next semester or batch, so earlier results keep their values. Only the
/// session timeout and the lockout change at once (Q-06).
/// </summary>
public interface IParameterAdministrationService
{
    Task<IReadOnlyList<ParameterListItemDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<ParameterDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The warning to confirm before an unusually large change (Q-26); null when there is none or it is confirmed.</summary>
    Task<string?> FindWarningAsync(ParameterChange change, CancellationToken cancellationToken = default);

    /// <summary>Plans a new value. A change that has not started yet is replaced by it.</summary>
    /// <returns>The first day of the new value.</returns>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The value is refused, or it is a large change that nobody confirmed.</exception>
    Task<DateOnly> ChangeAsync(ParameterChange change, CancellationToken cancellationToken = default);
}
