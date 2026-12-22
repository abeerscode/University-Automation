using UA.Entities.Common;

namespace UA.DataAccess.Interface.Common;

/// <summary>
/// The one exception to "nothing is deleted" (BR-42, ACA1): a line of a curriculum version or an equivalence table may be
/// removed while its version or table is a Draft. The no-hard-delete interceptor refuses the delete otherwise.
/// </summary>
public interface IDraftLineRepository<T> : IRepository<T>
    where T : class, IDraftLine
{
    /// <summary>Marks the line for removal at the next save.</summary>
    void Remove(T line);
}
