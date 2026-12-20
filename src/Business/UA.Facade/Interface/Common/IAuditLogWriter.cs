using UA.Entities.Administration.Enums;

namespace UA.Facade.Interface.Common;

/// <summary>
/// Writes the audit entries of actions that change no row: opening a personal document and exporting personal data
/// (NFR-PRV-01, FR-SEC-12). Changes are logged by the data access layer.
/// </summary>
internal interface IAuditLogWriter
{
    /// <summary>The caller saves before it hands anything to the user.</summary>
    Task AddAsync(AuditAction action, string moduleCode, string entityName, string? entityKey, string summary,
        CancellationToken cancellationToken = default);
}
