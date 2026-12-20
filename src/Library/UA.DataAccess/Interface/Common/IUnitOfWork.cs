using UA.Framework.Exceptions;

namespace UA.DataAccess.Interface.Common;

/// <summary>Saves the changes of one use case (ADR-0003).</summary>
public interface IUnitOfWork
{
    /// <exception cref="ConcurrencyException">A row changed after it was read, or the same row was added twice (SR-12).</exception>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs a multi-step action all-or-nothing (SR-12). Pending changes are saved before the commit; on any
    /// exception everything is rolled back and the tracked changes are discarded. A nested call joins the
    /// outer transaction.
    /// </summary>
    /// <remarks>The action may run again after a transient database failure, so it must load its own data.</remarks>
    Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken cancellationToken = default);
}
