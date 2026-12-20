using UA.Framework.Common;

namespace UA.Facade.Tests.Framework;

public class PagedResultTests
{
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(20, 1, false)]
    [InlineData(21, 2, true)]
    public void Total_pages_round_up(int totalCount, int expectedPages, bool hasNext)
    {
        var page = new PagedResult<int>([], PageNumber: 1, PageSize: 20, totalCount);

        Assert.Equal(expectedPages, page.TotalPages);
        Assert.Equal(hasNext, page.HasNext);
        Assert.False(page.HasPrevious);
    }

    [Theory]
    [InlineData(1, 236, 1)]
    [InlineData(12, 236, 12)]
    [InlineData(13, 236, 12)]   // past the end: the last page
    [InlineData(50, 236, 12)]
    [InlineData(0, 236, 1)]
    [InlineData(-3, 236, 1)]
    [InlineData(4, 0, 1)]       // an empty list has one page
    public void PageFor_keeps_the_page_within_the_list(int requested, int totalCount, int expected) =>
        Assert.Equal(expected, ListPaging.PageFor(requested, totalCount));

    [Fact]
    public void Every_list_has_20_rows_per_page() => Assert.Equal(20, ListPaging.PageSize);
}
