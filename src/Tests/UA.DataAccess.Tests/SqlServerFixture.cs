using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using UA.DataAccess.Data;
using UA.DataAccess.Data.Interceptors;
using UA.DataAccess.Tests.Common;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Tests.Shared;

[assembly: AssemblyFixture(typeof(UA.DataAccess.Tests.SqlServerFixture))]

namespace UA.DataAccess.Tests;

/// <summary>New databases for each test run on the SQL Server of this computer, with all migrations applied (ADR-0017).</summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private const string Main = "DataAccess";

    private TestSqlServer? _server;

    private TestSqlServer Server => _server ?? throw new InvalidOperationException("The fixture has not started yet.");

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        _server = await TestSqlServer.OpenAsync(cancellationToken);

        await using var context = CreateContext();
        await context.Database.MigrateAsync(cancellationToken);

        await using var probeContext = CreateProbeContext(new FixedClock(), new FakeUser());
        var creator = probeContext.GetService<IRelationalDatabaseCreator>();
        await creator.CreateAsync(cancellationToken);
        await creator.CreateTablesAsync(cancellationToken);
    }

    /// <summary>A test database; its name gets the prefix of the test databases when it has none.</summary>
    public string ConnectionString(string database) => Server.ConnectionString(database);

    /// <summary>"master" or "msdb", for tests that work on the server itself.</summary>
    public string SystemConnectionString(string database) => Server.SystemConnectionString(database);

    /// <summary>The real model on the migrated database.</summary>
    public UniversityAutomationDbContext CreateContext() => new(Options(Main).Options);

    /// <summary>The real model with the interceptors the application uses.</summary>
    public UniversityAutomationDbContext CreateContext(IClock clock, ICurrentUser user, AuditContext? auditContext = null) =>
        new(Options(Main).AddInterceptors(
            new NoHardDeleteInterceptor(), new AuditInterceptor(clock, user, auditContext ?? new AuditContext())).Options);

    /// <summary>The test-only model, with the audit interceptor attached.</summary>
    public ProbeContext CreateProbeContext(IClock clock, ICurrentUser user, AuditContext? auditContext = null) =>
        new(Options("Probe").AddInterceptors(new AuditInterceptor(clock, user, auditContext ?? new AuditContext())).Options);

    public ValueTask DisposeAsync() => _server?.DisposeAsync() ?? ValueTask.CompletedTask;

    private DbContextOptionsBuilder<UniversityAutomationDbContext> Options(string database) =>
        new DbContextOptionsBuilder<UniversityAutomationDbContext>().UseSqlServer(ConnectionString(database));
}
