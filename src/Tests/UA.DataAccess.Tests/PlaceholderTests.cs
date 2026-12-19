namespace UA.DataAccess.Tests;

/// <summary>Proves the container starts and EF Core reaches it. Replace with the first schema tests.</summary>
public class PlaceholderTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Database_is_reachable()
    {
        await using var context = fixture.CreateContext();

        Assert.True(await context.Database.CanConnectAsync(TestContext.Current.CancellationToken));
    }
}
