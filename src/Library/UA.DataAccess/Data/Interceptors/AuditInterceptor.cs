using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.DataAccess.Data.Interceptors;

/// <summary>
/// Sets the audit columns on every save and writes the audit log of the tables in <see cref="AuditedTables"/>
/// (FR-SEC-07, SR-13). The entries are saved in the transaction of the change: neither exists without the other.
/// </summary>
internal sealed class AuditInterceptor(IClock clock, ICurrentUser currentUser, AuditContext auditContext) : SaveChangesInterceptor
{
    /// <summary>Stands for a value that is not logged.</summary>
    public const string HiddenValue = AuditContext.HiddenValue;

    private static readonly HashSet<string> AuditColumns =
    [
        nameof(AuditableEntity.Id), nameof(AuditableEntity.CreatedAt), nameof(AuditableEntity.CreatedBy),
        nameof(AuditableEntity.UpdatedAt), nameof(AuditableEntity.UpdatedBy), nameof(AuditableEntity.RowVersion)
    ];

    private List<ChangedRow> _changedRows = [];
    private IDbContextTransaction? _transaction;

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        SetAuditColumns(eventData.Context!);
        if (FindAuditedChanges(eventData.Context!).Count > 0)
            throw new InvalidOperationException("Use SaveChangesAsync: it writes the audit log.");
        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        var context = eventData.Context!;
        SetAuditColumns(context);

        // The keys of new rows, and of rows that refer to them, are known only after the save. The entries therefore
        // need a second save.
        _changedRows = FindAuditedChanges(context);
        if (_changedRows.Count > 0 && context.Database.CurrentTransaction is null)
            _transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        var context = eventData.Context!;
        var changedRows = _changedRows;
        _changedRows = []; // the save below comes through here again
        if (changedRows.Count > 0)
        {
            context.AddRange(changedRows.Select(ToEntry));
            await context.SaveChangesAsync(cancellationToken);
            if (_transaction is not null)
                await _transaction.CommitAsync(cancellationToken);
            await EndTransactionAsync();
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override async Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        await EndTransactionAsync();
        await base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    public override async Task SaveChangesCanceledAsync(DbContextEventData eventData, CancellationToken cancellationToken = default)
    {
        await EndTransactionAsync();
        await base.SaveChangesCanceledAsync(eventData, cancellationToken);
    }

    /// <summary>Rolls back when the transaction was not committed.</summary>
    private async Task EndTransactionAsync()
    {
        _changedRows = [];
        if (_transaction is null)
            return;

        await _transaction.DisposeAsync();
        _transaction = null;
    }

    private void SetAuditColumns(DbContext context)
    {
        var now = clock.Now;
        foreach (var entry in context.ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedBy = currentUser.UserId ?? auditContext.JobUserId;
                entry.Entity.UpdatedAt = null;
                entry.Entity.UpdatedBy = null;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Entity.UpdatedBy = currentUser.UserId ?? auditContext.JobUserId;

                // Creation facts never change, even when a detached entity is attached with Update().
                entry.Property(e => e.CreatedAt).IsModified = false;
                entry.Property(e => e.CreatedBy).IsModified = false;
            }
        }
    }

    private List<ChangedRow> FindAuditedChanges(DbContext context)
    {
        List<ChangedRow> changedRows = [];
        foreach (var row in context.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            if (AuditedTables.Find(row.Metadata.ClrType) is not { } table)
                continue;

            var isNew = row.State == EntityState.Added;
            if (isNew && auditContext.SkipsNewRows)
                continue;

            var fields = row.Properties
                .Where(field => !AuditColumns.Contains(field.Metadata.Name) && !table.NotLogged.Contains(field.Metadata.Name))
                .Where(field => isNew || field.IsModified || table.AlwaysLogged.Contains(field.Metadata.Name))
                .Select(field => (field, isNew ? null : Format(field.OriginalValue)))
                .ToList();
            if (fields.Exists(field => isNew || field.Item2 != Format(field.field.CurrentValue) || field.field.IsTemporary))
                changedRows.Add(new ChangedRow(row, table, isNew, fields));
        }

        return changedRows;
    }

    private AuditEntry ToEntry(ChangedRow changed)
    {
        var entry = new AuditEntry
        {
            OccurredAt = clock.Now,
            UserAccountId = currentUser.UserId ?? auditContext.UserId,
            ActingAppointmentId = auditContext.ActingAppointmentId,
            ModuleCode = auditContext.ModuleCode ?? changed.Table.ModuleCode,
            Action = changed.IsNew ? AuditAction.Created : AuditAction.Updated,
            EntityName = $"{changed.Row.Metadata.GetSchema()}.{changed.Row.Metadata.GetTableName()}",
            EntityKey = KeyOf(changed.Row),
            Summary = auditContext.Summary,
            SourceAddress = auditContext.SourceAddress
        };
        foreach (var (field, oldValue) in changed.Fields)
        {
            var newValue = Format(field.CurrentValue);
            if (oldValue == newValue && (newValue is null || !changed.Table.AlwaysLogged.Contains(field.Metadata.Name)))
                continue;

            var isHidden = changed.Table.WithoutValue.Contains(field.Metadata.Name);
            entry.Changes.Add(new AuditEntryChange
            {
                FieldName = field.Metadata.Name,
                OldValue = isHidden && oldValue is not null ? HiddenValue : oldValue,
                NewValue = isHidden && newValue is not null ? HiddenValue : newValue
            });
        }

        return entry;
    }

    private static string KeyOf(EntityEntry row) =>
        string.Join(',', row.Metadata.FindPrimaryKey()!.Properties.Select(key => Format(row.Property(key.Name).CurrentValue)));

    private static string? Format(object? value) => value switch
    {
        null => null,
        byte[] bytes => Convert.ToHexString(bytes), // by content, so that a change is seen
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTimeOffset time => time.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString()
    };

    private sealed record ChangedRow(
        EntityEntry Row, AuditedTable Table, bool IsNew, IReadOnlyList<(PropertyEntry Field, string? OldValue)> Fields);
}
