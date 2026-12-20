using UA.Facade.DTO.Administration;
using UA.Framework.Common;

namespace UA.Facade.Interface.Administration;

/// <summary>
/// Reads the append-only audit log (FR-SEC-07). Only the System Administrator, the Registrar and the Controller may do so
/// (NFR-SEC-06). The entries are written by the data access layer with the change itself.
/// </summary>
public interface IAuditLogService
{
    /// <summary>The newest entries first.</summary>
    Task<PagedResult<AuditListItemDto>> SearchAsync(AuditSearchRequest request, CancellationToken cancellationToken = default);

    Task<AuditDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The record types that appear in the log, for the filter.</summary>
    Task<IReadOnlyList<string>> GetEntityNamesAsync(CancellationToken cancellationToken = default);
}
