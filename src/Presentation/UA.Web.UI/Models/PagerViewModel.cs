using UA.Framework.Common;

namespace UA.Web.UI.Models;

/// <summary>The line under a paged list (UI-42). The links keep the filters of the query string and change "page".</summary>
public sealed record PagerViewModel(int PageNumber, int PageSize, int TotalPages, int TotalCount)
{
    /// <summary>Page numbers shown on each side of the current one.</summary>
    private const int Around = 2;

    public static PagerViewModel For<T>(PagedResult<T> result) =>
        new(result.PageNumber, result.PageSize, result.TotalPages, result.TotalCount);

    public int FirstRow => TotalCount == 0 ? 0 : ((PageNumber - 1) * PageSize) + 1;

    public int LastRow => Math.Min(PageNumber * PageSize, TotalCount);

    /// <summary>The page numbers to show: the first, the last and those near the current one; null marks a gap.</summary>
    public IReadOnlyList<int?> Numbers()
    {
        var numbers = new List<int?>();
        for (var page = 1; page <= TotalPages; page++)
        {
            if (page == 1 || page == TotalPages || Math.Abs(page - PageNumber) <= Around)
                numbers.Add(page);
            else if (numbers[^1] is not null)
                numbers.Add(null);
        }
        return numbers;
    }
}
