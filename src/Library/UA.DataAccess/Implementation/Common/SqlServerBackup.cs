using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using UA.DataAccess.Interface.Common;

namespace UA.DataAccess.Implementation.Common;

/// <remarks>It opens connections of its own: BACKUP and RESTORE cannot run inside a transaction.</remarks>
internal sealed partial class SqlServerBackup(string connectionString) : IDatabaseBackup
{
    /// <summary>A large database may need hours; NFR-AVL-02 allows 8 for a recovery.</summary>
    private const int CommandTimeoutSeconds = 8 * 60 * 60;

    private const int LogIsTooEarly = 4326;
    private const byte LostConnectionClass = 20;

    public string DatabaseName => new SqlConnectionStringBuilder(connectionString).InitialCatalog;

    public async Task BackUpFullAsync(string path, string certificate, IProgress<int> progress, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(progress, cancellationToken);
        await RequireFullRecoveryAsync(connection, cancellationToken);
        await ExecuteAsync(connection, $"BACKUP DATABASE {Quote(DatabaseName)} TO DISK = @path WITH {Options(certificate)}", cancellationToken, path);
    }

    public async Task BackUpLogAsync(string path, string certificate, IProgress<int> progress, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(progress, cancellationToken);
        await RequireFullRecoveryAsync(connection, cancellationToken);
        await ExecuteAsync(connection, $"BACKUP LOG {Quote(DatabaseName)} TO DISK = @path WITH {Options(certificate)}", cancellationToken, path);
    }

    public async Task<bool> IsCompleteAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(new Progress<int>(), cancellationToken);
        try
        {
            await ExecuteAsync(connection, "RESTORE VERIFYONLY FROM DISK = @path WITH CHECKSUM", cancellationToken, path);
            return true;
        }
        catch (SqlException exception) when (exception.Class < LostConnectionClass)
        {
            return false;
        }
    }

    public async Task TestRestoreAsync(string fullPath, IReadOnlyList<string> logPaths, IProgress<int> progress,
        CancellationToken cancellationToken = default)
    {
        // The random part makes sure that the copy, which is dropped below, is never a database that existed before.
        var copyName = $"{DatabaseName}_RestoreTest_{Guid.NewGuid():N}";
        await using var connection = await OpenAsync(new Progress<int>(), cancellationToken);
        var moves = await FindMovesAsync(connection, fullPath, copyName, cancellationToken);
        var copy = Quote(copyName);
        var steps = logPaths.Count + 3;
        try
        {
            await ExecuteAsync(connection, $"RESTORE DATABASE {copy} FROM DISK = @path WITH CHECKSUM, NORECOVERY, {moves}", cancellationToken, fullPath);
            Report(1);
            for (var i = 0; i < logPaths.Count; i++)
            {
                await RestoreLogAsync(connection, copy, logPaths[i], cancellationToken);
                Report(i + 2);
            }

            await ExecuteAsync(connection, $"RESTORE DATABASE {copy} WITH RECOVERY", cancellationToken);
            Report(steps - 1);
            await ExecuteAsync(connection, $"DBCC CHECKDB ({copy}) WITH NO_INFOMSGS", cancellationToken);
            Report(steps);
        }
        finally
        {
            await DropCopyAsync(copyName);
        }

        void Report(int step) => progress.Report(step * 100 / steps);
    }

    private static async Task RestoreLogAsync(SqlConnection connection, string copy, string path, CancellationToken cancellationToken)
    {
        try
        {
            await ExecuteAsync(connection, $"RESTORE LOG {copy} FROM DISK = @path WITH CHECKSUM, NORECOVERY", cancellationToken, path);
        }
        catch (SqlException exception) when (exception.Errors.Cast<SqlError>().Any(error => error.Number == LogIsTooEarly))
        {
            // It was made while the full backup ran, and the full backup holds its changes already.
        }
    }

    /// <summary>Also runs after a failure or a cancellation, on a connection of its own.</summary>
    private async Task DropCopyAsync(string copyName)
    {
        await using var connection = await OpenAsync(new Progress<int>(), CancellationToken.None);
        await ExecuteAsync(connection, $"IF DB_ID(@path) IS NOT NULL DROP DATABASE {Quote(copyName)}", CancellationToken.None, copyName);
    }

    private static string Options(string certificate) =>
        $"FORMAT, INIT, CHECKSUM, COMPRESSION, STATS = 5, ENCRYPTION (ALGORITHM = AES_256, SERVER CERTIFICATE = {Quote(certificate)})";

    /// <summary>In the simple recovery model there are no log backups, so up to a day of work could be lost (NFR-AVL-02).</summary>
    private async Task RequireFullRecoveryAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        var model = await ScalarAsync(connection, "SELECT recovery_model_desc FROM sys.databases WHERE name = @value", DatabaseName, cancellationToken);
        if (model as string != "FULL")
            throw new InvalidOperationException(
                $"The database uses the recovery model {model}. Run: ALTER DATABASE {Quote(DatabaseName)} SET RECOVERY FULL. Then make a full backup.");
    }

    /// <summary>The copy gets files of its own in the default folders of SQL Server.</summary>
    private static async Task<string> FindMovesAsync(SqlConnection connection, string fullPath, string copyName, CancellationToken cancellationToken)
    {
        var dataFolder = (string)(await ScalarAsync(connection, "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400))", "", cancellationToken))!;
        var logFolder = (string)(await ScalarAsync(connection, "SELECT CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(400))", "", cancellationToken))!;
        await using var command = Command(connection, "RESTORE FILELISTONLY FROM DISK = @path");
        command.Parameters.Add(new SqlParameter("@path", SqlDbType.NVarChar, 400) { Value = fullPath });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        List<string> moves = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            var isLog = reader.GetString(reader.GetOrdinal("Type")) == "L";
            var target = $"{(isLog ? logFolder : dataFolder)}{copyName}_{moves.Count}.{(isLog ? "ldf" : "mdf")}";
            moves.Add($"MOVE {Text(reader.GetString(reader.GetOrdinal("LogicalName")))} TO {Text(target)}");
        }

        return string.Join(", ", moves);
    }

    private async Task<SqlConnection> OpenAsync(IProgress<int> progress, CancellationToken cancellationToken)
    {
        var settings = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        var connection = new SqlConnection(settings.ConnectionString);
        connection.InfoMessage += (_, message) =>
        {
            foreach (Match match in PercentProcessed().Matches(message.Message))
                progress.Report(int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
        };
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql, CancellationToken cancellationToken, string? path = null)
    {
        await using var command = Command(connection, sql);
        if (path is not null)
            command.Parameters.Add(new SqlParameter("@path", SqlDbType.NVarChar, 400) { Value = path });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<object?> ScalarAsync(SqlConnection connection, string sql, string value, CancellationToken cancellationToken)
    {
        await using var command = Command(connection, sql);
        command.Parameters.Add(new SqlParameter("@value", SqlDbType.NVarChar, 400) { Value = value });
        return await command.ExecuteScalarAsync(cancellationToken);
    }

    // SQL Server takes no parameters for names here. Every name goes through Quote or Text.
    private static SqlCommand Command(SqlConnection connection, string sql) => new(sql, connection) { CommandTimeout = CommandTimeoutSeconds };

    private static string Quote(string name) => $"[{name.Replace("]", "]]", StringComparison.Ordinal)}]";

    private static string Text(string value) => $"N'{value.Replace("'", "''", StringComparison.Ordinal)}'";

    /// <summary>"35 percent processed."; the language of the server must be English, otherwise no percentage is shown.</summary>
    [GeneratedRegex(@"(\d{1,3}) percent processed")]
    private static partial Regex PercentProcessed();
}
