using UA.DataAccess.Data;
using UA.DataAccess.Interface.Common;
using UA.Entities.Common;

namespace UA.DataAccess.Implementation.Common;

internal sealed class DraftLineRepository<T>(UniversityAutomationDbContext context) : IDraftLineRepository<T>
    where T : class, IDraftLine
{
    private readonly Repository<T> _inner = new(context);

    public Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default) => _inner.GetByIdAsync(id, cancellationToken);

    public IQueryable<T> Query() => _inner.Query();

    public Task AddAsync(T entity, CancellationToken cancellationToken = default) => _inner.AddAsync(entity, cancellationToken);

    public void Update(T entity) => _inner.Update(entity);

    public void Remove(T line) => context.Set<T>().Remove(line);
}
