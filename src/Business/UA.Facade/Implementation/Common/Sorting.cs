using System.Linq.Expressions;
using UA.Framework.Common;

namespace UA.Facade.Implementation.Common;

internal static class Sorting
{
    public static IOrderedQueryable<T> SortBy<T, TKey>(this IQueryable<T> query, Expression<Func<T, TKey>> column, SortOrder order) =>
        order.Descending ? query.OrderByDescending(column) : query.OrderBy(column);
}
