using System.Data;
using Microsoft.Data.SqlClient;

namespace UA.Tests.Shared;

/// <summary>
/// The SQL Server that is already running for development, used by the tests in databases of their own (ADR-0017). No test
/// starts a container. Every test database has a name with <see cref="Prefix"/>, and nothing here opens or drops another one.
/// </summary>
/// <remarks>Both test projects with a database compile this file; see their project files.</remarks>
internal sealed class TestSqlServer : IAsyncDisposable
{
    public const string Prefix = "UasTest_";

    private const string Variable = "UNIVERSITYAUTOMATION_DB";
    private const int LockTimeoutSeconds = 600;

    private readonly string _server;
    private readonly SqlConnection _lock;

    private TestSqlServer(string server, SqlConnection @lock) => (_server, _lock) = (server, @lock);

    /// <summary>Waits until no other test run uses the server, then removes what a run that was stopped halfway left behind.</summary>
    public static async Task<TestSqlServer> OpenAsync(CancellationToken cancellationToken)
    {
        var server = Environment.GetEnvironmentVariable(Variable)
            ?? throw new InvalidOperationException($"Set {Variable} to the SQL Server on this computer. Claude Code reads it from .claude/settings.local.json.");
        RequireLocal(server);

        // Not from the pool, because the lock lives as long as this connection.
        var connection = new SqlConnection(new SqlConnectionStringBuilder(server) { InitialCatalog = "master", Pooling = false }.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
        }
        catch (SqlException exception)
        {
            await connection.DisposeAsync();
            throw new InvalidOperationException("The tests cannot reach SQL Server on this computer. Start it with: docker compose up -d", exception);
        }

        var result = new TestSqlServer(server, connection);
        try
        {
            await result.TakeLockAsync(cancellationToken);
            await result.DropAllAsync(cancellationToken);
            return result;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    /// <param name="database">The name without the prefix, or with it.</param>
    public string ConnectionString(string database) =>
        new SqlConnectionStringBuilder(_server) { InitialCatalog = NameOf(database) }.ConnectionString;

    /// <summary>For the few tests that work on the server itself, such as those of the backups.</summary>
    public string SystemConnectionString(string database) => database is "master" or "msdb"
        ? new SqlConnectionStringBuilder(_server) { InitialCatalog = database }.ConnectionString
        : throw new ArgumentException($"{database} is not a system database that the tests may open.", nameof(database));

    public static string NameOf(string database) =>
        database.StartsWith(Prefix, StringComparison.Ordinal) ? database : Prefix + database;

    /// <summary>Drops the test databases and lets the next test run start.</summary>
    public async ValueTask DisposeAsync()
    {
        try
        {
            await DropAllAsync(CancellationToken.None);
        }
        finally
        {
            await _lock.DisposeAsync();
        }
    }

    /// <summary>Invented data and test databases belong on this computer only, never on a live server.</summary>
    internal static void RequireLocal(string connectionString)
    {
        var server = new SqlConnectionStringBuilder(connectionString).DataSource;
        var host = server.Replace("tcp:", "", StringComparison.OrdinalIgnoreCase).Split(',', '\\')[0].Trim();
        if (host.ToLowerInvariant() is not ("localhost" or "127.0.0.1" or "::1" or "." or "(local)"))
            throw new InvalidOperationException($"Tests and sample data use only a SQL Server on this computer, not on {host}.");
    }

    /// <summary>Two test runs at once would use the same databases, and are too much for a small computer.</summary>
    private async Task TakeLockAsync(CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("sys.sp_getapplock", _lock)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = LockTimeoutSeconds + 30
        };
        command.Parameters.AddWithValue("@Resource", "UasTests");
        command.Parameters.AddWithValue("@LockMode", "Exclusive");
        command.Parameters.AddWithValue("@LockOwner", "Session");
        command.Parameters.AddWithValue("@LockTimeout", LockTimeoutSeconds * 1000);
        var answer = command.Parameters.Add("@Answer", SqlDbType.Int);
        answer.Direction = ParameterDirection.ReturnValue;
        await command.ExecuteNonQueryAsync(cancellationToken);
        if ((int)answer.Value < 0)
            throw new InvalidOperationException($"Another test run still uses the SQL Server after {LockTimeoutSeconds / 60} minutes. Wait for it, or stop it, and run the tests again.");
    }

    private async Task DropAllAsync(CancellationToken cancellationToken)
    {
        SqlConnection.ClearAllPools();
        List<string> names = [];
        await using (var command = new SqlCommand("SELECT name FROM sys.databases WHERE LEFT(name, LEN(@prefix)) = @prefix", _lock))
        {
            command.Parameters.AddWithValue("@prefix", Prefix);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                names.Add(reader.GetString(0));
        }

        foreach (var name in names.Where(name => name.StartsWith(Prefix, StringComparison.Ordinal)))
        {
            // A database in the middle of a restore cannot be set to single user, but it has no users either.
            await using var command = new SqlCommand($"""
                IF DATABASEPROPERTYEX(@name, 'Status') = 'ONLINE' ALTER DATABASE {Quote(name)} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE {Quote(name)};
                """, _lock) { CommandTimeout = 120 };
            command.Parameters.AddWithValue("@name", name);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static string Quote(string name) => $"[{name.Replace("]", "]]", StringComparison.Ordinal)}]";
}
