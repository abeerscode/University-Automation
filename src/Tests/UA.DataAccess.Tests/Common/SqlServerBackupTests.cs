using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using UA.DataAccess.Implementation.Common;
using UA.Tests.Shared;

namespace UA.DataAccess.Tests.Common;

/// <summary>
/// Real backups and restores of a small database of its own (FR-SEC-13, NFR-AVL-02, NFR-AVL-03). The server is also the one for
/// development (ADR-0017), so each test takes its certificate, key, files and backup history away again.
/// </summary>
public sealed class SqlServerBackupTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private const string Certificate = "UasTest]Backup";
    private const string Folder = "/var/opt/mssql/data/";

    private readonly string _database = $"{TestSqlServer.Prefix}Backup'{Guid.NewGuid():N}"[..28];
    private readonly Progress _progress = new();
    private bool _madeMasterKey;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private SqlServerBackup Backup => new(fixture.ConnectionString(_database));

    private string Path(string time, string kind) => $"{Folder}{_database}_{time}_{kind}";

    public async ValueTask InitializeAsync()
    {
        if (await ReadAsync("master", "SELECT COUNT(*) FROM sys.symmetric_keys WHERE name = '##MS_DatabaseMasterKey##'") == 0)
        {
            await RunAsync("master", $"CREATE MASTER KEY ENCRYPTION BY PASSWORD = '{Guid.NewGuid()}aA1!';");
            _madeMasterKey = true;
        }

        await RunAsync("master", $"""
            IF CERT_ID('[UasTest]]Backup]') IS NULL CREATE CERTIFICATE [UasTest]]Backup] WITH SUBJECT = 'Test';
            CREATE DATABASE [{_database}];
            """);
        await RunAsync(_database, "CREATE TABLE Mark (Value int NOT NULL); INSERT Mark VALUES (1);");
    }

    public async ValueTask DisposeAsync()
    {
        SqlConnection.ClearAllPools();
        var name = _database.Replace("'", "''");
        await RunAsync("master", $"""
            ALTER DATABASE [{_database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
            DROP DATABASE [{_database}];
            EXEC msdb.dbo.sp_delete_database_backuphistory @database_name = N'{name}';
            EXEC sys.xp_delete_files N'{Folder}{name}_*';
            DROP CERTIFICATE [UasTest]]Backup];
            """);
        if (_madeMasterKey)
            await RunAsync("master", "DROP MASTER KEY;");
    }

    [Fact]
    public async Task NFRAVL03_Backups_are_encrypted_and_a_test_restore_leaves_no_copy()
    {
        var full = Path("20270110_020000", "full.bak");
        var log = Path("20270110_030000", "log.trn");
        await Backup.BackUpFullAsync(full, Certificate, _progress, Token);
        await RunAsync(_database, "INSERT Mark VALUES (2);");
        await Backup.BackUpLogAsync(log, Certificate, _progress, Token);

        await Backup.TestRestoreAsync(full, [log], _progress, Token);

        Assert.Equal(100, _progress.Last);
        Assert.Equal(0, await ReadAsync("master", "SELECT COUNT(*) FROM sys.databases WHERE name LIKE 'UasTest[_]%RestoreTest%'"));
        Assert.Equal(2, await ReadAsync("msdb", $"SELECT COUNT(*) FROM dbo.backupset WHERE database_name = N'{_database.Replace("'", "''")}' AND key_algorithm = 'aes_256' AND has_backup_checksums = 1"));
        Assert.True(await Backup.IsCompleteAsync(full, Token));
        Assert.False(await Backup.IsCompleteAsync(Folder + "missing.bak", Token));
    }

    [Fact]
    public async Task NFRAVL03_A_gap_in_the_log_backups_fails_the_test_and_leaves_no_copy()
    {
        var full = Path("20270110_020000", "full.bak");
        var second = Path("20270110_040000", "log.trn");
        await Backup.BackUpFullAsync(full, Certificate, _progress, Token);
        await RunAsync(_database, "INSERT Mark VALUES (2);");
        await Backup.BackUpLogAsync(Path("20270110_030000", "log.trn"), Certificate, _progress, Token);
        await RunAsync(_database, "INSERT Mark VALUES (3);");
        await Backup.BackUpLogAsync(second, Certificate, _progress, Token);

        await Assert.ThrowsAsync<SqlException>(() => Backup.TestRestoreAsync(full, [second], _progress, Token));

        Assert.Equal(0, await ReadAsync("master", "SELECT COUNT(*) FROM sys.databases WHERE name LIKE 'UasTest[_]%RestoreTest%'"));
    }

    [Fact]
    public async Task NFRAVL02_A_log_backup_made_before_the_end_of_the_full_one_is_left_out()
    {
        var early = Path("20270110_010000", "log.trn");
        var full = Path("20270110_020000", "full.bak");
        await Backup.BackUpFullAsync(Path("20270109_020000", "full.bak"), Certificate, _progress, Token);
        await Backup.BackUpLogAsync(early, Certificate, _progress, Token);
        await RunAsync(_database, "INSERT Mark VALUES (2);");
        await Backup.BackUpFullAsync(full, Certificate, _progress, Token);

        await Backup.TestRestoreAsync(full, [early], _progress, Token);
    }

    [Fact]
    public async Task NFRAVL02_A_database_without_a_full_log_is_refused()
    {
        await RunAsync("master", $"ALTER DATABASE [{_database}] SET RECOVERY SIMPLE;");

        var problem = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Backup.BackUpFullAsync(Path("20270110_020000", "full.bak"), Certificate, _progress, Token));

        Assert.Contains("SET RECOVERY FULL", problem.Message);
    }

    /// <summary>docs/operations/restore-uas.sql, with other values at the top.</summary>
    [Fact]
    public async Task NFRAVL02_The_recovery_script_goes_back_to_a_chosen_time_in_a_new_database()
    {
        await Backup.BackUpFullAsync(Path(await DhakaTimeAsync(), "full.bak"), Certificate, _progress, Token);
        await RunAsync(_database, "INSERT Mark VALUES (2);");
        await Task.Delay(1100, Token);
        await Backup.BackUpLogAsync(Path(await DhakaTimeAsync(), "log.trn"), Certificate, _progress, Token);
        await Task.Delay(1100, Token);
        var stopAt = await TextAsync("SELECT CONVERT(char(19), SYSDATETIMEOFFSET() AT TIME ZONE 'Bangladesh Standard Time', 126)");
        await Task.Delay(1100, Token);
        await RunAsync(_database, "INSERT Mark VALUES (3);");
        await Backup.BackUpLogAsync(Path(await DhakaTimeAsync(), "log.trn"), Certificate, _progress, Token);

        var latest = $"{TestSqlServer.Prefix}Latest{Guid.NewGuid():N}";
        var earlier = $"{TestSqlServer.Prefix}Earlier{Guid.NewGuid():N}";
        try
        {
            await RunAsync("master", await ScriptAsync(latest, null));
            await RunAsync("master", await ScriptAsync(earlier, stopAt));

            Assert.Equal(3, await ReadAsync(latest, "SELECT MAX(Value) FROM Mark"));
            Assert.Equal(2, await ReadAsync(earlier, "SELECT MAX(Value) FROM Mark"));
            Assert.Equal(3, await ReadAsync(_database, "SELECT MAX(Value) FROM Mark"));
            var problem = await Assert.ThrowsAsync<SqlException>(async () => await RunAsync("master", await ScriptAsync(latest, null)));
            Assert.Contains("exists already", problem.Message);
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await RunAsync("master", $"DROP DATABASE IF EXISTS [{latest}]; DROP DATABASE IF EXISTS [{earlier}];");
        }
    }

    /// <summary>A full backup can only be restored to its end. One that ran at the chosen time would bring later changes back.</summary>
    [Fact]
    public async Task NFRAVL02_The_recovery_script_leaves_out_a_full_backup_that_ended_after_the_chosen_time()
    {
        await Backup.BackUpFullAsync(Path(await DhakaTimeAsync(), "full.bak"), Certificate, _progress, Token);
        await RunAsync(_database, "INSERT Mark VALUES (2);");
        await Task.Delay(1100, Token);
        var start = await DhakaTimeAsync();
        await Task.Delay(1100, Token);
        var stopAt = await TextAsync("SELECT CONVERT(char(19), SYSDATETIMEOFFSET() AT TIME ZONE 'Bangladesh Standard Time', 126)");
        await Task.Delay(1100, Token);
        await RunAsync(_database, "INSERT Mark VALUES (3);");
        await Backup.BackUpFullAsync(Path(start, "full.bak"), Certificate, _progress, Token);
        await Backup.BackUpLogAsync(Path(await DhakaTimeAsync(), "log.trn"), Certificate, _progress, Token);

        var target = $"{TestSqlServer.Prefix}Between{Guid.NewGuid():N}";
        try
        {
            await RunAsync("master", await ScriptAsync(target, stopAt));
            Assert.Equal(2, await ReadAsync(target, "SELECT MAX(Value) FROM Mark"));
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await RunAsync("master", $"DROP DATABASE IF EXISTS [{target}];");
        }
    }

    private Task<string> DhakaTimeAsync() =>
        TextAsync("SELECT FORMAT(SYSDATETIMEOFFSET() AT TIME ZONE 'Bangladesh Standard Time', 'yyyyMMdd_HHmmss')");

    private async Task<string> ScriptAsync(string target, string? stopAt)
    {
        var script = await File.ReadAllTextAsync(System.IO.Path.Combine(RepositoryRoot(), "docs", "operations", "restore-uas.sql"), Token);
        var changed = Setting("Folder", Folder.TrimEnd('/')).Invoke(script);
        changed = Setting("Source", _database).Invoke(changed);
        changed = Setting("Target", target).Invoke(changed);
        if (stopAt is not null)
            changed = changed.Replace("DECLARE @StopAt datetime2(0)  = NULL;", $"DECLARE @StopAt datetime2(0)  = '{stopAt}';", StringComparison.Ordinal);
        return changed.Replace("\nGO\n", "\n", StringComparison.Ordinal);

        static Func<string, string> Setting(string name, string value) => text =>
            new Regex($@"(DECLARE @{name} nvarchar\(\d+\) = N')[^']*'").Replace(text, match => match.Groups[1].Value + value.Replace("'", "''") + "'", 1);
    }

    private static string RepositoryRoot([CallerFilePath] string thisFile = "") =>
        System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(thisFile)!, "..", "..", "..", ".."));

    private string ConnectionString(string database) =>
        database is "master" or "msdb" ? fixture.SystemConnectionString(database) : fixture.ConnectionString(database);

    private async Task RunAsync(string database, string sql)
    {
        await using var connection = new SqlConnection(ConnectionString(database));
        await connection.OpenAsync(Token);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 120 };
        await command.ExecuteNonQueryAsync(Token);
    }

    private async Task<int> ReadAsync(string database, string sql) => (int)(await ScalarAsync(database, sql))!;

    private async Task<string> TextAsync(string sql) => (string)(await ScalarAsync("master", sql))!;

    private async Task<object?> ScalarAsync(string database, string sql)
    {
        await using var connection = new SqlConnection(ConnectionString(database));
        await connection.OpenAsync(Token);
        await using var command = new SqlCommand(sql, connection);
        return await command.ExecuteScalarAsync(Token);
    }

    private sealed class Progress : IProgress<int>
    {
        public int Last { get; private set; }

        public void Report(int value) => Last = value;
    }
}
