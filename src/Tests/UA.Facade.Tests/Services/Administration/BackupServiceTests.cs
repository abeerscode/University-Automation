using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Options;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class BackupServiceTests
{
    private const int AdministratorId = 7;

    private readonly FixedClock _clock = new();
    private readonly List<BackupRun> _backups = [];
    private readonly List<RestoreRun> _restores = [];
    private readonly List<BackgroundJob> _jobs = [];
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IDatabaseBackup _database = Substitute.For<IDatabaseBackup>();
    private readonly IBackupFiles _files = Substitute.For<IBackupFiles>();
    private readonly AuditContext _auditContext = new();
    private readonly BackupOptions _options = new() { Folder = "/backup", OffsiteFolder = "/offsite", Certificate = "Cert" };

    public BackupServiceTests()
    {
        _database.DatabaseName.Returns("Uas");
        _files.CanSeeFolder().Returns(true);
        _files.ServerPath(Arg.Any<string>()).Returns(call => "/backup/" + call.Arg<string>());
        _files.FindSize(Arg.Any<string>()).Returns(1000);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private BackupService Pages() => new(_backups.AsRepository(), _restores.AsRepository(), _jobs.AsRepository(),
        new List<UserAccount> { new() { Id = AdministratorId, DisplayName = "Admin" } }.AsRepository(),
        _unitOfWork, _access, _auditContext, Options.Create(_options), _clock);

    private BackupJobService Jobs(TimeSpan? heartbeat = null) => new(_backups.AsRepository(), _restores.AsRepository(), _jobs.AsRepository(), _database, _files,
        _unitOfWork, _auditContext, Options.Create(_options), _clock) { Heartbeat = heartbeat ?? TimeSpan.FromSeconds(3) };

    private BackupRun Add(BackupKind kind, DateTimeOffset startedAt, RunStatus status = RunStatus.Succeeded)
    {
        var run = new BackupRun
        {
            Id = _backups.Count + 1, Kind = kind, StartedAt = startedAt, FinishedAt = startedAt.AddMinutes(1), Status = status,
            FileName = $"{kind}{_backups.Count}", KeepAs = kind == BackupKind.Full ? BackupRetention.Daily : null
        };
        _backups.Add(run);
        return run;
    }

    [Fact]
    public async Task FRSEC13_Every_action_needs_its_permission()
    {
        _access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().GetStatusAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().ListAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().RequestBackupAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().RequestRestoreTestAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().ListFullBackupsAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().RecordRecoveryAsync(new RecoveryRecord(1, _clock.Now, _clock.Now, _clock.Now, "x"), Token));
        Assert.Empty(_jobs);
        Assert.Empty(_restores);
    }

    [Fact]
    public async Task SR04_Seeing_the_status_does_not_allow_to_run_anything()
    {
        Add(BackupKind.Full, _clock.Now.AddHours(-1));
        _access.RequireAsync(Permissions.BackupRun, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));

        Assert.False((await Pages().GetStatusAsync(Token)).MayRun);
        Assert.Single((await Pages().ListAsync(1, Token)).Items);
        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().RequestBackupAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().RequestRestoreTestAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().ListFullBackupsAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Pages().RecordRecoveryAsync(new RecoveryRecord(1, _clock.Now, _clock.Now, _clock.Now, "x"), Token));
    }

    [Fact]
    public async Task SR15_The_progress_is_saved_and_a_failed_save_does_not_end_the_backup()
    {
        var backup = new TaskCompletionSource();
        _database.BackUpFullAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                call.Arg<IProgress<int>>().Report(35);
                return backup.Task;
            });
        List<decimal> saved = [];
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            if (_backups.Count == 0 || _backups[0].Status != RunStatus.Running || _jobs[0].ProgressPercent == 0)
                return 1;
            saved.Add(_jobs[0].ProgressPercent);
            if (saved.Count == 3)
                backup.SetResult();
            return saved.Count == 1 ? throw new InvalidOperationException("The connection was lost.") : 1;
        });

        Assert.Null(await Jobs(TimeSpan.FromMilliseconds(10)).RunAsync(BackupLane.FullAndTest, Token));

        Assert.Equal(35, saved[0]);
        Assert.True(saved.Count >= 3);
        Assert.Equal((RunStatus.Succeeded, JobStatus.Completed), (_backups[0].Status, _jobs[0].Status));
    }

    [Fact]
    public async Task FRSEC13_A_backup_is_queued_once_and_made_by_the_job()
    {
        await Pages().RequestBackupAsync(Token);
        await Assert.ThrowsAsync<BusinessRuleException>(() => Pages().RequestBackupAsync(Token));
        _jobs[0].CreatedBy = AdministratorId;

        Assert.Null(await Jobs().RunAsync(BackupLane.FullAndTest, Token));

        Assert.Equal(JobStatus.Completed, Assert.Single(_jobs).Status);
        Assert.Equal(100, _jobs[0].ProgressPercent);
        var run = Assert.Single(_backups);
        Assert.Equal((RunStatus.Succeeded, BackupRetention.Monthly, 1000L, true), (run.Status, run.KeepAs, run.SizeBytes, run.IsEncrypted));
        Assert.Equal("Uas_20270110_090000_full.bak", run.FileName);
        Assert.Equal(AdministratorId, _auditContext.JobUserId);
        await _database.Received(1).BackUpFullAsync("/backup/" + run.FileName, "Cert", Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NFRAVL02_The_schedule_makes_a_full_backup_and_then_hourly_logs()
    {
        await Jobs().RunAsync(BackupLane.Log, Token);
        Assert.Empty(_jobs);

        await Jobs().RunAsync(BackupLane.FullAndTest, Token);
        await Jobs().RunAsync(BackupLane.FullAndTest, Token);
        Assert.Equal(BackupKind.Full, Assert.Single(_backups).Kind);

        _clock.Now = _clock.Now.AddMinutes(56);
        await Jobs().RunAsync(BackupLane.Log, Token);
        await Jobs().RunAsync(BackupLane.Log, Token);
        Assert.Equal([BackupKind.Full, BackupKind.Log], _backups.Select(b => b.Kind));
        Assert.Null(_backups[1].KeepAs);
    }

    [Fact]
    public async Task FRSEC13_A_failed_backup_keeps_its_cause()
    {
        _database.BackUpFullAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("The disk is full."));

        Assert.Equal("The disk is full.", await Jobs().RunAsync(BackupLane.FullAndTest, Token));

        Assert.Equal((RunStatus.Failed, "The disk is full."), (_backups[0].Status, _backups[0].ErrorMessage));
        Assert.Equal((JobStatus.Failed, "The disk is full."), (_jobs[0].Status, _jobs[0].ErrorMessage));
        _files.DidNotReceive().Remove(Arg.Any<string>());
        Assert.Contains((await Pages().GetStatusAsync(Token)).Jobs, j => j.ErrorMessage == "The disk is full.");
    }

    [Theory]
    [InlineData(true, RunStatus.Succeeded)]
    [InlineData(false, RunStatus.Failed)]
    public async Task NFRAVL02_A_backup_that_the_site_left_counts_only_when_its_file_is_complete(bool isComplete, RunStatus expected)
    {
        Add(BackupKind.Full, _clock.Now.AddHours(-1));
        var log = Add(BackupKind.Log, _clock.Now.AddMinutes(-5), RunStatus.Running);
        _jobs.Add(new BackgroundJob { Id = 1, JobType = BackupJobTypes.Log, Status = JobStatus.Running, HeartbeatAt = _clock.Now.AddMinutes(-3) });
        _database.IsCompleteAsync("/backup/" + log.FileName, Arg.Any<CancellationToken>()).Returns(isComplete);

        await Jobs().RunAsync(BackupLane.Log, Token);

        Assert.Equal(expected, log.Status);
        Assert.Equal(isComplete, log.ErrorMessage is null);
        Assert.Equal(JobStatus.Failed, _jobs[0].Status);
    }

    [Fact]
    public async Task FRSEC13_A_job_with_a_heartbeat_is_left_to_its_site()
    {
        _jobs.Add(new BackgroundJob { Id = 1, JobType = BackupJobTypes.Full, Status = JobStatus.Running, HeartbeatAt = _clock.Now.AddSeconds(-30) });

        await Jobs().RunAsync(BackupLane.FullAndTest, Token);

        Assert.Equal(JobStatus.Running, Assert.Single(_jobs).Status);
        Assert.Empty(_backups);
    }

    [Fact]
    public async Task NFRAVL03_A_restore_test_uses_the_newest_full_backup_and_the_logs_after_it()
    {
        Add(BackupKind.Full, _clock.Now.AddDays(-1));
        Add(BackupKind.Log, _clock.Now.AddHours(-8));
        var full = Add(BackupKind.Full, _clock.Now.AddHours(-7));
        var log = Add(BackupKind.Log, _clock.Now.AddMinutes(-40));
        await Pages().RequestRestoreTestAsync(Token);

        Assert.Null(await Jobs().RunAsync(BackupLane.FullAndTest, Token));

        await _database.Received(1).TestRestoreAsync("/backup/" + full.FileName, Arg.Is<IReadOnlyList<string>>(paths => paths.Single() == "/backup/" + log.FileName),
            Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>());
        var run = Assert.Single(_restores);
        Assert.Equal((RunStatus.Succeeded, RestorePurpose.Test, full.Id, log.StartedAt), (run.Status, run.Purpose, run.BackupRunId, run.RestoredTo));
    }

    [Fact]
    public async Task FRSEC13_A_test_without_a_backup_is_refused() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => Pages().RequestRestoreTestAsync(Token));

    [Fact]
    public async Task NFRAVL03_Each_backup_is_copied_off_site_and_a_failure_is_tried_again()
    {
        var bad = Add(BackupKind.Log, _clock.Now.AddHours(-2));
        var good = Add(BackupKind.Full, _clock.Now.AddHours(-1));
        _files.CopyOffsiteAsync(bad.FileName, Arg.Any<CancellationToken>()).Returns(
            _ => Task.FromException(new IOException("The file cannot be read.")), _ => Task.CompletedTask);

        Assert.Equal("The file cannot be read.", await Jobs().RunAsync(BackupLane.Offsite, Token));
        Assert.Equal((null, _clock.Now), (bad.OffsiteCopiedAt, good.OffsiteCopiedAt)); // the newer file does not wait for the older

        Assert.Null(await Jobs().RunAsync(BackupLane.Offsite, Token));
        Assert.Equal(_clock.Now, bad.OffsiteCopiedAt);
        await _files.Received(1).CopyOffsiteAsync(good.FileName, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NFRAVL03_Old_files_go_after_a_new_full_backup()
    {
        for (var day = 31; day >= 1; day--)
            Add(BackupKind.Full, _clock.Now.AddDays(-day));

        Assert.Null(await Jobs().RunAsync(BackupLane.FullAndTest, Token));

        Assert.Equal([_backups[0], _backups[1]], _backups.Where(b => b.RemovedAt is not null));
        _files.Received(2).Remove(Arg.Any<string>());
    }

    [Fact]
    public async Task NFRAVL03_A_file_that_cannot_be_removed_is_shown_and_the_others_go()
    {
        for (var day = 31; day >= 1; day--)
            Add(BackupKind.Full, _clock.Now.AddDays(-day));
        _files.When(f => f.Remove(_backups[0].FileName)).Do(_ => throw new UnauthorizedAccessException("Access denied."));

        Assert.Contains("Access denied.", await Jobs().RunAsync(BackupLane.FullAndTest, Token));

        Assert.Equal([_backups[1]], _backups.Where(b => b.RemovedAt is not null));
        Assert.Equal((JobStatus.Completed, RunStatus.Succeeded), (_jobs[0].Status, _backups[^1].Status));
        Assert.Contains("1 old files could not be removed", Assert.Single((await Pages().GetStatusAsync(Token)).Jobs).ErrorMessage);
    }

    [Fact]
    public async Task NFRAVL02_A_failed_log_backup_leads_to_a_new_full_backup_when_logs_work_again()
    {
        Add(BackupKind.Full, _clock.Now.AddHours(-4));
        Add(BackupKind.Log, _clock.Now.AddHours(-2), RunStatus.Failed);
        await Jobs().RunAsync(BackupLane.FullAndTest, Token);
        Assert.Equal(2, _backups.Count);

        Add(BackupKind.Log, _clock.Now.AddHours(-1));
        _database.BackUpFullAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException(new IOException("The disk is full.")), _ => Task.CompletedTask);
        await Jobs().RunAsync(BackupLane.FullAndTest, Token);
        await Jobs().RunAsync(BackupLane.FullAndTest, Token);
        Assert.Equal(1, _backups.Count(b => b is { Kind: BackupKind.Full, Status: RunStatus.Failed })); // it waits before it tries again

        _clock.Now = _clock.Now.AddMinutes(15);
        await Jobs().RunAsync(BackupLane.FullAndTest, Token);
        await Jobs().RunAsync(BackupLane.FullAndTest, Token);
        Assert.Equal(2, _backups.Count(b => b is { Kind: BackupKind.Full, Status: RunStatus.Succeeded }));
    }

    [Fact]
    public async Task FRSEC13_Without_a_folder_nothing_runs_and_the_page_says_so()
    {
        _options.Folder = "";

        Assert.Null(await Jobs().RunAsync(BackupLane.FullAndTest, Token));

        Assert.Empty(_jobs);
        Assert.Contains("No backup is made", Assert.Single((await Pages().GetStatusAsync(Token)).Problems));
        await Assert.ThrowsAsync<BusinessRuleException>(() => Pages().RequestBackupAsync(Token));
    }

    [Fact]
    public async Task FRSEC13_A_recovery_is_recorded_with_times_that_fit()
    {
        var full = Add(BackupKind.Full, _clock.Now.AddHours(-10).AddSeconds(12));
        var good = new RecoveryRecord(full.Id, _clock.Now.AddHours(-3), _clock.Now.AddHours(-1), _clock.Now.AddHours(-4), " Disk failure ");

        await Assert.ThrowsAsync<BusinessRuleException>(() => Pages().RecordRecoveryAsync(good with { FinishedAt = _clock.Now.AddMinutes(1) }, Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => Pages().RecordRecoveryAsync(good with { FinishedAt = good.StartedAt.AddMinutes(-1) }, Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => Pages().RecordRecoveryAsync(good with { RestoredTo = full.StartedAt.AddSeconds(-13) }, Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => Pages().RecordRecoveryAsync(good with { RestoredTo = good.FinishedAt.AddMinutes(1) }, Token));
        await Assert.ThrowsAsync<NotFoundException>(() => Pages().RecordRecoveryAsync(good with { BackupRunId = 99 }, Token));
        var failed = Add(BackupKind.Full, full.StartedAt, RunStatus.Failed);
        await Assert.ThrowsAsync<NotFoundException>(() => Pages().RecordRecoveryAsync(good with { BackupRunId = failed.Id }, Token));
        Assert.Equal(full.Id, Assert.Single(await Pages().ListFullBackupsAsync(Token)).Id);
        await Pages().RecordRecoveryAsync(good, Token);

        // The minute of the backup itself, and transactions saved after the recovery started.
        await Pages().RecordRecoveryAsync(good with { RestoredTo = full.StartedAt.AddSeconds(-12) }, Token);
        await Pages().RecordRecoveryAsync(good with { RestoredTo = good.StartedAt.AddMinutes(5) }, Token);

        Assert.Equal(3, _restores.Count);
        var run = _restores[0];
        Assert.Equal((RestorePurpose.Recovery, RunStatus.Succeeded, "Disk failure"), (run.Purpose, run.Status, run.Notes));
    }
}
