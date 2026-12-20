namespace UA.Framework.Common;

/// <summary>The size of the pages of every list (UI-42).</summary>
public static class ListPaging
{
    public const int PageSize = 20;

    /// <summary>The page to show: the one asked for, kept between the first and the last page of the list.</summary>
    public static int PageFor(int requested, int totalCount, int pageSize = PageSize)
    {
        var lastPage = Math.Max(1, (int)Math.Ceiling(totalCount / (decimal)pageSize));
        return Math.Clamp(requested, 1, lastPage);
    }
}

/// <summary>One page of a server-side list.</summary>
/// <param name="Items">The rows of this page.</param>
/// <param name="PageNumber">1-based page number.</param>
/// <param name="PageSize">Rows per page; greater than zero.</param>
/// <param name="TotalCount">Rows in the whole list.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (decimal)PageSize);

    public bool HasPrevious => PageNumber > 1;

    public bool HasNext => PageNumber < TotalPages;
}
