using UA.Framework.Security;

namespace UA.Facade.Tests.Framework;

public class RolesTests
{
    [Fact]
    public void Section3_defines_19_distinct_user_classes()
    {
        Assert.Equal(19, Roles.All.Distinct().Count());
        Assert.Equal(19, Roles.All.Count);
    }
}
