using UA.Facade.DTO.Administration;
using UA.Framework.Exceptions;

namespace UA.Facade.Interface.Administration;

/// <summary>The texts of the notifications, which the System Administrator maintains per channel (FR-SEC-15).</summary>
public interface ITemplateService
{
    Task<IReadOnlyList<TemplateEventDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<TemplateDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The new text is used for messages from now on. Messages that wait already keep theirs.</summary>
    /// <exception cref="BusinessRuleException">The text breaks a rule of its event or channel.</exception>
    /// <exception cref="ConcurrencyException">Someone else changed the template meanwhile.</exception>
    Task SaveAsync(SaveTemplateRequest request, CancellationToken cancellationToken = default);
}
