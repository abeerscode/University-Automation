using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;
using UA.DataAccess.Data;

[assembly: AssemblyFixture(typeof(UA.DataAccess.Tests.SqlServerFixture))]

namespace UA.DataAccess.Tests;

/// <summary>One SQL Server 2022 container per test run, with all migrations applied (ADR-0005).</summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(TestContext.Current.CancellationToken);

        await using var context = CreateContext();
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    public UniversityAutomationDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<UniversityAutomationDbContext>().UseSqlServer(ConnectionString).Options);

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
