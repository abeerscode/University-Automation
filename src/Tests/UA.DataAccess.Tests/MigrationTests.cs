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

    [Fact]
    public async Task Every_table_of_the_model_exists_with_its_primary_key_and_nothing_waits_for_a_migration()
    {
        await using var context = fixture.CreateContext();
        var expected = context.Model.GetEntityTypes().Select(t => $"{t.GetSchema()}.{t.GetTableName()}").Distinct().Order(StringComparer.Ordinal).ToList();

        var found = await context.Database.SqlQuery<string>(
            $"SELECT SCHEMA_NAME(t.schema_id) + '.' + t.name AS Value FROM sys.tables t JOIN sys.key_constraints k ON k.parent_object_id = t.object_id AND k.type = 'PK'")
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Empty(expected.Except(found));
        Assert.False(context.Database.HasPendingModelChanges());
    }
}
