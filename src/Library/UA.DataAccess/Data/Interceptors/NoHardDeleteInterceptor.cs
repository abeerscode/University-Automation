using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using UA.Entities.Common;

namespace UA.DataAccess.Data.Interceptors;

/// <summary>Refuses to delete any row that is not an <see cref="ITemporaryRecord"/> (BR-42).</summary>
internal sealed class NoHardDeleteInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        RefuseDeletes(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        RefuseDeletes(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void RefuseDeletes(DbContext? context)
    {
        var entry = context?.ChangeTracker.Entries()
            .FirstOrDefault(e => e.State == EntityState.Deleted && e.Entity is not ITemporaryRecord);
        if (entry is not null)
            throw new InvalidOperationException(
                $"{entry.Metadata.DisplayName()} is protected history and cannot be deleted (BR-42). Use a status, a version or a reversing entry.");
    }
}
