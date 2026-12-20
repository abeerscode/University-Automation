using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Interface.Common;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Common;

internal sealed class AuditLogWriter(
    IRepository<AuditEntry> entries, ICurrentUser currentUser, AuditContext auditContext, IClock clock) : IAuditLogWriter
{
    public Task AddAsync(AuditAction action, string moduleCode, string entityName, string? entityKey, string summary,
        CancellationToken cancellationToken = default) => entries.AddAsync(new AuditEntry
        {
            OccurredAt = clock.Now,
            UserAccountId = currentUser.UserId ?? auditContext.UserId,
            ActingAppointmentId = auditContext.ActingAppointmentId,
            ModuleCode = auditContext.ModuleCode ?? moduleCode,
            Action = action,
            EntityName = entityName,
            EntityKey = entityKey,
            Summary = summary.Length > 500 ? summary[..500] : summary, // sec.AuditEntry.Summary
            SourceAddress = auditContext.SourceAddress
        }, cancellationToken);
}
