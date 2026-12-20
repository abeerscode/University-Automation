/*
  Restores the UAS database from its backups (FR-SEC-13, NFR-AVL-02). See backup-and-restore.md.

  It makes a NEW database and never overwrites one. Check the new database first; then let the site use it.
  Run it as a server administrator with sqlcmd or SQL Server Management Studio, after changing the four values below.
*/
DECLARE @Folder nvarchar(300) = N'/var/opt/mssql/backup';            -- the backup folder, as SQL Server sees it
DECLARE @Source nvarchar(100) = N'UniversityAutomationDb';           -- the database that was backed up
DECLARE @Target nvarchar(100) = N'UniversityAutomationDb_Restored';  -- the new database
DECLARE @StopAt datetime2(0)  = NULL;  -- the time in Dhaka to go back to, for example '2027-01-10T14:30:00'. NULL: as late as possible

SET NOCOUNT ON;
IF DB_ID(@Target) IS NOT NULL
    THROW 50000, 'A database with the name in @Target exists already. Choose another name.', 1;

-- 1. Find the files. Their names hold the time in Dhaka: <database>_yyyyMMdd_HHmmss_full.bak and ..._log.trn
DECLARE @Files TABLE (Path nvarchar(400) NOT NULL, IsFull bit NOT NULL, MadeAt datetime2(0) NOT NULL);
INSERT @Files (Path, IsFull, MadeAt)
SELECT f.full_filesystem_path, IIF(n.Rest LIKE N'%[_]full.bak', 1, 0),
       CONVERT(datetime2(0), LEFT(n.Rest, 8) + ' ' + SUBSTRING(n.Rest, 10, 2) + ':' + SUBSTRING(n.Rest, 12, 2) + ':' + SUBSTRING(n.Rest, 14, 2))
FROM sys.dm_os_enumerate_filesystem(@Folder, N'*') AS f
CROSS APPLY (SELECT SUBSTRING(f.file_or_directory_name, LEN(@Source) + 2, 300) AS Rest) AS n
WHERE f.is_directory = 0
  AND LEFT(f.file_or_directory_name, LEN(@Source) + 1) = @Source + N'_'
  AND (n.Rest LIKE REPLICATE(N'[0-9]', 8) + N'[_]' + REPLICATE(N'[0-9]', 6) + N'[_]full.bak'
    OR n.Rest LIKE REPLICATE(N'[0-9]', 8) + N'[_]' + REPLICATE(N'[0-9]', 6) + N'[_]log.trn');

-- The chosen time, by the clock of this server: STOPAT uses that.
DECLARE @ServerStopAt datetime2(0) = CONVERT(datetime2(0),
    SWITCHOFFSET(@StopAt AT TIME ZONE 'Bangladesh Standard Time', DATEPART(TZOFFSET, SYSDATETIMEOFFSET())));
DECLARE @Path nvarchar(400), @MadeAt datetime2(0), @Full nvarchar(400), @FullAt datetime2(0), @DataUpTo datetime2(0);
DECLARE @Sql nvarchar(max), @Moves nvarchar(max), @Restored int = 0;
DECLARE @List TABLE (LogicalName nvarchar(128), PhysicalName nvarchar(260), Type char(1), FileGroupName nvarchar(128), Size numeric(20, 0),
    MaxSize numeric(20, 0), FileId bigint, CreateLSN numeric(25, 0), DropLSN numeric(25, 0), UniqueId uniqueidentifier, ReadOnlyLSN numeric(25, 0),
    ReadWriteLSN numeric(25, 0), BackupSizeInBytes bigint, SourceBlockSize int, FileGroupId int, LogGroupGUID uniqueidentifier,
    DifferentialBaseLSN numeric(25, 0), DifferentialBaseGUID uniqueidentifier, IsReadOnly bit, IsPresent bit, TDEThumbprint varbinary(32),
    SnapshotUrl nvarchar(360));

-- SQL Server notes when each restored backup ended, in the time of the server that made it. This is how far the data goes, in Dhaka.
DECLARE @HowFar nvarchar(max) = N'
    SELECT TOP (1) @DataUpTo = DATEADD(minute, 360 - IIF(b.time_zone = 127, DATEPART(TZOFFSET, SYSDATETIMEOFFSET()), b.time_zone * 15), b.backup_finish_date)
    FROM msdb.dbo.restorehistory AS r JOIN msdb.dbo.backupset AS b ON b.backup_set_id = r.backup_set_id
    WHERE r.destination_database_name = @Target ORDER BY r.restore_history_id DESC';

-- 2. Restore the newest full backup that ended before the chosen time, under the new name and with files of its own.
DECLARE Fulls CURSOR LOCAL STATIC FOR
    SELECT Path, MadeAt FROM @Files WHERE IsFull = 1 AND (@StopAt IS NULL OR MadeAt < @StopAt) ORDER BY MadeAt DESC;
OPEN Fulls;
FETCH NEXT FROM Fulls INTO @Path, @MadeAt;
WHILE @@FETCH_STATUS = 0 AND @Full IS NULL
BEGIN
    BEGIN TRY
        DELETE @List;
        INSERT @List EXEC sys.sp_executesql N'RESTORE FILELISTONLY FROM DISK = @Path', N'@Path nvarchar(400)', @Path;
        SELECT @Moves = STRING_AGG(CONVERT(nvarchar(max), CONCAT(N'MOVE N''', REPLACE(LogicalName, '''', ''''''), N''' TO N''',
            CONVERT(nvarchar(300), IIF(Type = 'L', SERVERPROPERTY('InstanceDefaultLogPath'), SERVERPROPERTY('InstanceDefaultDataPath'))),
            REPLACE(@Target, '''', ''''''), N'_', FileId, IIF(Type = 'L', N'.ldf''', N'.mdf'''))), N', ')
        FROM @List;
        SET @Sql = CONCAT(N'RESTORE DATABASE ', QUOTENAME(@Target), N' FROM DISK = @Path WITH CHECKSUM, NORECOVERY, ', @Moves);
        EXEC sys.sp_executesql @Sql, N'@Path nvarchar(400)', @Path;
        EXEC sys.sp_executesql @HowFar, N'@Target nvarchar(100), @DataUpTo datetime2(0) OUTPUT', @Target, @DataUpTo OUTPUT;
        IF @StopAt IS NULL OR @DataUpTo <= @StopAt
            SELECT @Full = @Path, @FullAt = @MadeAt;
        ELSE
            PRINT CONCAT('This backup ended after the chosen time, an older one is tried: ', @Path);
    END TRY
    BEGIN CATCH
        PRINT CONCAT('Not usable, an older one is tried: ', @Path, ' (', ERROR_MESSAGE(), ')');
    END CATCH;

    -- The name was free at the start, so this is the copy that was just made.
    IF @Full IS NULL AND DB_ID(@Target) IS NOT NULL
    BEGIN
        SET @Sql = CONCAT(N'DROP DATABASE ', QUOTENAME(@Target));
        EXEC sys.sp_executesql @Sql;
    END;
    FETCH NEXT FROM Fulls INTO @Path, @MadeAt;
END;
IF @Full IS NULL
    THROW 50000, 'No usable full backup was found. Check @Folder, @Source and @StopAt, and that the certificate is in the master database.', 1;
PRINT CONCAT('Full backup: ', @Full);

-- 3. Add the log backups, up to the first one made after the chosen time.
DECLARE @End datetime2(0) = (SELECT MIN(MadeAt) FROM @Files WHERE IsFull = 0 AND MadeAt >= @StopAt);
SET @Sql = CONCAT(N'RESTORE LOG ', QUOTENAME(@Target), N' FROM DISK = @Path WITH CHECKSUM, NORECOVERY',
    IIF(@ServerStopAt IS NULL, N'', CONCAT(N', STOPAT = ''', CONVERT(nvarchar(30), @ServerStopAt, 126), N'''')));
DECLARE Logs CURSOR LOCAL STATIC FOR
    SELECT Path FROM @Files WHERE IsFull = 0 AND MadeAt >= @FullAt AND (@End IS NULL OR MadeAt <= @End) ORDER BY MadeAt;
OPEN Logs;
FETCH NEXT FROM Logs INTO @Path;
WHILE @@FETCH_STATUS = 0
BEGIN
    BEGIN TRY
        EXEC sys.sp_executesql @Sql, N'@Path nvarchar(400)', @Path;
        SET @Restored += 1;
    END TRY
    BEGIN CATCH
        -- A log backup made while the full one ran is too early, and an incomplete file cannot be read. If a needed file is
        -- missing, every later one fails as well: then the result below shows an earlier time than expected.
        PRINT CONCAT('Left out: ', @Path, ' (', ERROR_MESSAGE(), ')');
    END CATCH;
    FETCH NEXT FROM Logs INTO @Path;
END;
EXEC sys.sp_executesql @HowFar, N'@Target nvarchar(100), @DataUpTo datetime2(0) OUTPUT', @Target, @DataUpTo OUTPUT;

-- 4. Open the new database and check it.
SET @Sql = CONCAT(N'RESTORE DATABASE ', QUOTENAME(@Target), N' WITH RECOVERY');
EXEC sys.sp_executesql @Sql;
SET @Sql = CONCAT(N'DBCC CHECKDB (', QUOTENAME(@Target), N') WITH NO_INFOMSGS');
EXEC sys.sp_executesql @Sql;

SELECT @Target AS NewDatabase, @Full AS FullBackup, @Restored AS LogBackups,
       IIF(@DataUpTo > @StopAt, @StopAt, @DataUpTo) AS DataUpToInDhaka;
IF @DataUpTo < @StopAt
    PRINT 'The backups do not reach the chosen time. Compare DataUpToInDhaka with it before you go on.';
GO
