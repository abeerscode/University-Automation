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
}
