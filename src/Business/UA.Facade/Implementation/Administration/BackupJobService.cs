using System.Data.Common;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Administration;
using UA.Framework.Exceptions;
using UA.Framework.Options;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class BackupJobService(
    IRepository<BackupRun> backups, IRepository<RestoreRun> restores, IRepository<BackgroundJob> jobs, IDatabaseBackup database,
    IBackupFiles files, IUnitOfWork unitOfWork, AuditContext auditContext, IOptions<BackupOptions> options, IClock clock) : IBackupJobService
{
    private const string CutOff = "The site stopped while this ran. Nothing needs to be done: the next one runs by itself.";
    private const int MaxError = 2000;

    private static readonly TimeSpan DeadAfter = TimeSpan.FromMinutes(2);

    private readonly BackupOptions _options = options.Value;

    /// <summary>SR-15: the progress is never older than 5 seconds.</summary>
    internal TimeSpan Heartbeat { get; init; } = TimeSpan.FromSeconds(3);

    public async Task<string?> RunAsync(BackupLane lane, CancellationToken cancellationToken = default)
    {
        if (!_options.IsSetUp)
            return null;
        if (lane == BackupLane.Offsite)
            return await CopyOffsiteAsync(cancellationToken);

        string[] types = lane == BackupLane.Log ? [BackupJobTypes.Log] : [BackupJobTypes.Full, BackupJobTypes.RestoreTest];
        await CloseCutOffJobsAsync(types, cancellationToken);
        if (await jobs.Query().AnyAsync(j => types.Contains(j.JobType) && j.Status == JobStatus.Running, cancellationToken))
            return null; // another instance of the site works on it

        await QueueDueAsync(lane, cancellationToken);
        var job = await jobs.Query().Where(j => types.Contains(j.JobType) && j.Status == JobStatus.Queued)
            .OrderBy(j => j.CreatedAt).ThenBy(j => j.Id).FirstOrDefaultAsync(cancellationToken);
        if (job is null)
            return null;

        job.Status = JobStatus.Running;
        job.StartedAt = job.HeartbeatAt = clock.Now;
        job.AttemptCount++;
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            return null; // another instance took it
        }

        // The rows of the work belong to the person who asked for it (the schema of sec.BackgroundJob).
        auditContext.RunAs(job.CreatedBy, job.ActingAppointmentId);
        var problem = job.JobType == BackupJobTypes.RestoreTest
            ? await TestRestoreAsync(job, cancellationToken)
            : await BackUpAsync(job, job.JobType == BackupJobTypes.Full, cancellationToken);
        job.Status = problem is null ? JobStatus.Completed : JobStatus.Failed;
        job.ErrorMessage = problem;
        job.ProgressPercent = problem is null ? 100 : job.ProgressPercent;
        job.FinishedAt = clock.Now;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (problem is not null || job.JobType != BackupJobTypes.Full)
            return problem;

        // The backup is made. A clean-up that fails is shown with its job.
        job.ErrorMessage = await RemoveOldFilesAsync(cancellationToken);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
        return job.ErrorMessage;
    }

    private async Task QueueDueAsync(BackupLane lane, CancellationToken cancellationToken)
    {
        var type = lane == BackupLane.Log ? BackupJobTypes.Log : BackupJobTypes.Full;
        if (await jobs.Query().AnyAsync(j => j.JobType == type && j.Status == JobStatus.Queued, cancellationToken))
            return;

        var now = clock.Now;
        var lastFull = await LastAsync(BackupKind.Full, RunStatus.Succeeded, cancellationToken);
        var lastLog = await LastAsync(BackupKind.Log, RunStatus.Succeeded, cancellationToken);
        var lastFailedLog = await LastAsync(BackupKind.Log, RunStatus.Failed, cancellationToken);
        var lastFailedFull = await LastAsync(BackupKind.Full, RunStatus.Failed, cancellationToken);
        var isDue = lane == BackupLane.Log
            ? BackupRule.IsLogDue(now, lastFull, lastLog, lastFailedLog)
            : BackupRule.IsFullDue(now, _options.DailyHour, lastFull, lastFailedFull)
              || BackupRule.NeedsNewChain(now, lastFull, lastLog, lastFailedLog, lastFailedFull);
        if (!isDue)
            return;

        await jobs.AddAsync(BackupJobTypes.New(type), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private Task<DateTimeOffset?> LastAsync(BackupKind kind, RunStatus status, CancellationToken cancellationToken) =>
        backups.Query().Where(b => b.Kind == kind && b.Status == status).MaxAsync(b => (DateTimeOffset?)b.StartedAt, cancellationToken);

    /// <summary>Returns the problem, or null when the backup is made.</summary>
    private async Task<string?> BackUpAsync(BackgroundJob job, bool isFull, CancellationToken cancellationToken)
    {
        var startedAt = clock.Now;
        var monthly = await backups.Query().Where(b => b.KeepAs == BackupRetention.Monthly && b.Status == RunStatus.Succeeded)
            .Select(b => b.StartedAt).ToListAsync(cancellationToken);
        var time = startedAt.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        var run = new BackupRun
        {
            Kind = isFull ? BackupKind.Full : BackupKind.Log,
            KeepAs = !isFull ? null : BackupRule.IsMonthly(startedAt, monthly) ? BackupRetention.Monthly : BackupRetention.Daily,
            StartedAt = startedAt,
            Status = RunStatus.Running,
            IsEncrypted = true,
            FileName = isFull ? $"{database.DatabaseName}_{time}_full.bak" : $"{database.DatabaseName}_{time}_log.trn"
        };
        await backups.AddAsync(run, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var problem = await AttemptAsync(job, async progress =>
        {
            if (!files.CanSeeFolder())
                throw new IOException("The site cannot see the backup folder. Check Backup__SiteFolder and its access rights.");
            var path = files.ServerPath(run.FileName);
            await (isFull
                ? database.BackUpFullAsync(path, _options.Certificate, progress, cancellationToken)
                : database.BackUpLogAsync(path, _options.Certificate, progress, cancellationToken));
            run.SizeBytes = files.FindSize(run.FileName)
                ?? throw new IOException("SQL Server wrote the backup, but the site does not see the file. Check that Backup__Folder and Backup__SiteFolder are the same folder, then press \"Back up now\".");
        }, cancellationToken);

        run.Status = problem is null ? RunStatus.Succeeded : RunStatus.Failed;
        run.ErrorMessage = problem;
        run.FinishedAt = clock.Now;
        return problem;
    }

    private async Task<string?> TestRestoreAsync(BackgroundJob job, CancellationToken cancellationToken)
    {
        var usable = backups.Query().AsNoTracking().Where(b => b.Status == RunStatus.Succeeded && b.RemovedAt == null);
        var full = await usable.Where(b => b.Kind == BackupKind.Full).OrderByDescending(b => b.StartedAt).FirstOrDefaultAsync(cancellationToken);
        if (full is null)
            return "There is no full backup to test. Make one first.";

        // A log backup that started before the full one holds nothing that the full one lacks.
        var logs = await usable.Where(b => b.Kind == BackupKind.Log && b.StartedAt >= full.StartedAt).OrderBy(b => b.StartedAt)
            .ToListAsync(cancellationToken);
        var run = new RestoreRun
        {
            BackupRunId = full.Id, Purpose = RestorePurpose.Test, StartedAt = clock.Now, Status = RunStatus.Running,
            Notes = $"With {logs.Count} log backups."
        };
        await restores.AddAsync(run, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var problem = await AttemptAsync(job, progress => database.TestRestoreAsync(
            files.ServerPath(full.FileName), [.. logs.Select(l => files.ServerPath(l.FileName))], progress, cancellationToken), cancellationToken);

        run.Status = problem is null ? RunStatus.Succeeded : RunStatus.Failed;
        run.FinishedAt = clock.Now;
        if (problem is null)
            run.RestoredTo = logs.Count > 0 ? logs[^1].StartedAt : full.StartedAt;
        else
            run.Notes = Shorten(problem, 1000);
        return problem;
    }

    /// <summary>Runs the work, saves its progress meanwhile, and turns a failure into its message.</summary>
    private async Task<string?> AttemptAsync(BackgroundJob job, Func<IProgress<int>, Task> work, CancellationToken cancellationToken)
    {
        var latest = new LatestProgress();
        try
        {
            // The work uses a connection of its own, so the unit of work is free for the heartbeat. Nothing but the end of the
            // work itself may end this loop: a backup that goes on unseen would break the chain of log backups.
            var running = work(latest);
            while (await Task.WhenAny(running, Task.Delay(Heartbeat, cancellationToken)) != running && !cancellationToken.IsCancellationRequested)
            {
                job.ProgressPercent = latest.Value;
                job.HeartbeatAt = clock.Now;
                await SaveHeartbeatAsync(cancellationToken);
            }

            await running;
            return null;
        }
        catch (Exception exception) when (exception is DbException or IOException or UnauthorizedAccessException or InvalidOperationException
                                          && !cancellationToken.IsCancellationRequested)
        {
            return Shorten(exception.Message, MaxError);
        }
    }

    private async Task SaveHeartbeatAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception)
        {
            // The backup itself goes on, whatever happened here. The next heartbeat or the final save tries again.
        }
    }

    /// <summary>Files that are not at the other place yet, the oldest first. A failure is tried again with the next round.</summary>
    private async Task<string?> CopyOffsiteAsync(CancellationToken cancellationToken)
    {
        if (_options.OffsiteFolder.Length == 0)
            return null;

        var waiting = await backups.Query()
            .Where(b => b.Status == RunStatus.Succeeded && b.RemovedAt == null && b.OffsiteCopiedAt == null)
            .OrderBy(b => b.StartedAt).ToListAsync(cancellationToken);
        List<string> problems = [];
        foreach (var run in waiting)
        {
            try
            {
                await files.CopyOffsiteAsync(run.FileName, cancellationToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                problems.Add(exception.Message); // one bad file must not stop the others
                continue;
            }

            run.OffsiteCopiedAt = clock.Now;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Summarize(problems);
    }

    /// <summary>NFR-AVL-03: only after a new full backup, so nothing is removed while the backups fail.</summary>
    private async Task<string?> RemoveOldFilesAsync(CancellationToken cancellationToken)
    {
        var kept = await backups.Query().Where(b => b.Status == RunStatus.Succeeded && b.RemovedAt == null).ToListAsync(cancellationToken);
        var removable = BackupRule.FindRemovable([.. kept.Select(b =>
            new BackupFact(b.Id, b.Kind == BackupKind.Full, b.KeepAs == BackupRetention.Monthly, b.StartedAt))]).ToHashSet();
        List<string> problems = [];
        foreach (var run in kept.Where(b => removable.Contains(b.Id)))
        {
            try
            {
                files.Remove(run.FileName);
                run.RemovedAt = clock.Now;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                problems.Add(exception.Message);
            }
        }

        return Summarize(problems) is { } problem
            ? Shorten($"The backup is made, but {problems.Count} old files could not be removed. The next full backup tries again. {problem}", MaxError)
            : null;
    }

    private static string? Summarize(List<string> problems) => problems.Count switch
    {
        0 => null,
        1 => problems[0],
        _ => $"{problems[0]} {problems.Count - 1} more files failed."
    };

    /// <summary>A job without a heartbeat belongs to a site that stopped.</summary>
    private async Task CloseCutOffJobsAsync(string[] types, CancellationToken cancellationToken)
    {
        var limit = clock.Now - DeadAfter;
        var dead = await jobs.Query().Where(j => types.Contains(j.JobType) && j.Status == JobStatus.Running && j.HeartbeatAt < limit)
            .ToListAsync(cancellationToken);
        foreach (var job in dead)
        {
            job.Status = JobStatus.Failed;
            job.ErrorMessage = CutOff;
            job.FinishedAt = clock.Now;
            if (job.JobType == BackupJobTypes.RestoreTest)
                foreach (var run in await restores.Query().Where(r => r.Status == RunStatus.Running).ToListAsync(cancellationToken))
                    (run.Status, run.FinishedAt, run.Notes) = (RunStatus.Failed, clock.Now,
                        "The site stopped during the test. Look on the server for a database whose name contains _RestoreTest_ and remove it.");
            else
            {
                var kind = job.JobType == BackupJobTypes.Full ? BackupKind.Full : BackupKind.Log;
                foreach (var run in await backups.Query().Where(b => b.Kind == kind && b.Status == RunStatus.Running).ToListAsync(cancellationToken))
                    await SettleAsync(run, cancellationToken);
            }
        }

        if (dead.Count > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// SQL Server may have finished the file although the site stopped. Then the backup counts: without it the chain of log
    /// backups would have a gap. The same holds for the full backup that the database itself was restored from.
    /// </summary>
    private async Task SettleAsync(BackupRun run, CancellationToken cancellationToken)
    {
        run.FinishedAt = clock.Now;
        run.SizeBytes = files.FindSize(run.FileName);
        var isComplete = run.SizeBytes is not null && await database.IsCompleteAsync(files.ServerPath(run.FileName), cancellationToken);
        run.Status = isComplete ? RunStatus.Succeeded : RunStatus.Failed;
        run.ErrorMessage = isComplete ? null : CutOff;
    }

    private static string Shorten(string text, int length) => text.Length <= length ? text : text[..length];

    /// <summary>Keeps the newest percentage; the loop above saves it.</summary>
    private sealed class LatestProgress : IProgress<int>
    {
        private volatile int _value;

        public int Value => _value;

        public void Report(int value) => _value = Math.Clamp(value, 0, 100);
    }
}
