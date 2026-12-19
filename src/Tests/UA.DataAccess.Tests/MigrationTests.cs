using Microsoft.EntityFrameworkCore;

namespace UA.DataAccess.Tests;

public class MigrationTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task All_migrations_apply_to_an_empty_database()
    {
        await using var context = fixture.CreateContext();

        Assert.True(await context.Database.CanConnectAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await context.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken));
    }
}
