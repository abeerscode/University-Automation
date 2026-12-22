using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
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

    /// <summary>
    /// The entries of the filters as a file, newest first, without paging (FR-SEC-12). Needs the export permission too, and is
    /// itself logged, because the entries name people.
    /// </summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The format is not available yet, or there are too many rows.</exception>
    Task<FileDownload> ExportAsync(AuditSearchRequest request, ExportFormat format, CancellationToken cancellationToken = default);

    Task<AuditDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The record types that appear in the log, for the filter.</summary>
    Task<IReadOnlyList<string>> GetEntityNamesAsync(CancellationToken cancellationToken = default);
}
