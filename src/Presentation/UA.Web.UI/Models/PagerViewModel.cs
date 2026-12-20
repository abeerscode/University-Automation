using UA.Framework.Common;

namespace UA.Web.UI.Models;

/// <summary>The links below a paged list. They keep the filters of the query string and change "page".</summary>
public sealed record PagerViewModel(int PageNumber, int TotalPages, int TotalCount)
{
    public static PagerViewModel For<T>(PagedResult<T> result) => new(result.PageNumber, result.TotalPages, result.TotalCount);
}
