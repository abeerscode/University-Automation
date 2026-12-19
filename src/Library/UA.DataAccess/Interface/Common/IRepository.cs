namespace UA.DataAccess.Interface.Common;

/// <summary>
/// Generic data access for one table. There is no delete: protected history changes by status,
/// version or reversing entry (BR-42).
/// </summary>
public interface IRepository<T>
    where T : class
{
    /// <summary>Returns the tracked entity with this primary key, or null.</summary>
    Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default);

    /// <summary>A query for the Facade to shape. Read-only queries add <c>AsNoTracking()</c> and project to DTOs.</summary>
    IQueryable<T> Query();

    Task AddAsync(T entity, CancellationToken cancellationToken = default);

    /// <summary>Attaches a detached entity as modified. Tracked entities do not need it.</summary>
    void Update(T entity);
}
