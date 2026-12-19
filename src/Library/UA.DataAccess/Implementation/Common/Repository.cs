using UA.DataAccess.Data;
using UA.DataAccess.Interface.Common;

namespace UA.DataAccess.Implementation.Common;

internal sealed class Repository<T>(UniversityAutomationDbContext context) : IRepository<T>
    where T : class
{
    public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default) =>
        await context.Set<T>().FindAsync([id], cancellationToken);

    public IQueryable<T> Query() => context.Set<T>();

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
        await context.Set<T>().AddAsync(entity, cancellationToken);

    public void Update(T entity) => context.Set<T>().Update(entity);
}
