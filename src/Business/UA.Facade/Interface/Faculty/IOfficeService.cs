using UA.Facade.DTO.Faculty;

namespace UA.Facade.Interface.Faculty;

/// <summary>The offices in which non-faculty staff work (FR-FAC-04).</summary>
public interface IOfficeService
{
    /// <summary>Every office, by name. There are only a few.</summary>
    /// <exception cref="Framework.Exceptions.AccessDeniedException">The user may not keep the list of offices.</exception>
    Task<IReadOnlyList<OfficeDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <exception cref="Framework.Exceptions.NotFoundException">There is no such office.</exception>
    Task<OfficeDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes an office. An office is never deleted, only taken out of use. Returns its ID.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">A value is missing or taken, or staff still work in the office.</exception>
    /// <exception cref="Framework.Exceptions.ConcurrencyException">Someone changed the office in the meantime.</exception>
    Task<int> SaveAsync(SaveOfficeRequest request, CancellationToken cancellationToken = default);
}
