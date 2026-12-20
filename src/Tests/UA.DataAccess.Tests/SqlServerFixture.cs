using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Testcontainers.MsSql;
using UA.DataAccess.Data;
using UA.DataAccess.Data.Interceptors;
using UA.DataAccess.Tests.Common;
using UA.Framework.Security;
using UA.Framework.Time;

[assembly: AssemblyFixture(typeof(UA.DataAccess.Tests.SqlServerFixture))]

namespace UA.DataAccess.Tests;

/// <summary>One SQL Server 2022 container per test run, with all migrations applied (ADR-0005).</summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await _container.StartAsync(cancellationToken);

        await using var context = CreateContext();
        await context.Database.MigrateAsync(cancellationToken);

        await using var probeContext = CreateProbeContext(new FixedClock(), new FakeUser());
        var creator = probeContext.GetService<IRelationalDatabaseCreator>();
        await creator.CreateAsync(cancellationToken);
        await creator.CreateTablesAsync(cancellationToken);
    }

    public string ConnectionString(string database) =>
        new SqlConnectionStringBuilder(_container.GetConnectionString()) { InitialCatalog = database }.ConnectionString;

    /// <summary>The real model on the migrated database.</summary>
    public UniversityAutomationDbContext CreateContext() => new(Options("UniversityAutomationDb").Options);

    /// <summary>The real model with the interceptors the application uses.</summary>
    public UniversityAutomationDbContext CreateContext(IClock clock, ICurrentUser user, AuditContext? auditContext = null) =>
        new(Options("UniversityAutomationDb").AddInterceptors(
            new NoHardDeleteInterceptor(), new AuditInterceptor(clock, user, auditContext ?? new AuditContext())).Options);

    /// <summary>The test-only model, with the audit interceptor attached.</summary>
    public ProbeContext CreateProbeContext(IClock clock, ICurrentUser user, AuditContext? auditContext = null) =>
        new(Options("Probe").AddInterceptors(new AuditInterceptor(clock, user, auditContext ?? new AuditContext())).Options);

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    private DbContextOptionsBuilder<UniversityAutomationDbContext> Options(string database) =>
        new DbContextOptionsBuilder<UniversityAutomationDbContext>().UseSqlServer(ConnectionString(database));
}
