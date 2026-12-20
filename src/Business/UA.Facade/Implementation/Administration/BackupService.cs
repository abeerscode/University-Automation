using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Administration;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Options;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class BackupService(
    IRepository<BackupRun> backups, IRepository<RestoreRun> restores, IRepository<BackgroundJob> jobs, IRepository<UserAccount> accounts,
    IUnitOfWork unitOfWork, IAccessService access, AuditContext auditContext, IOptions<BackupOptions> options, IClock clock) : IBackupService
{
    private const string RuleId = "FR-SEC-13";
    private const int PageSize = ListPaging.PageSize;
    private const int ShownRestores = 10;

    public async Task<BackupStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.BackupView, cancellationToken);
        var succeeded = backups.Query().AsNoTracking().Where(b => b.Status == RunStatus.Succeeded);
        var facts = new BackupFacts(
            options.Value.IsSetUp, options.Value.OffsiteFolder.Length > 0,
            await succeeded.Where(b => b.Kind == BackupKind.Full).MaxAsync(b => (DateTimeOffset?)b.StartedAt, cancellationToken),
            await succeeded.Where(b => b.Kind == BackupKind.Log).MaxAsync(b => (DateTimeOffset?)b.StartedAt, cancellationToken),
            await restores.Query().Where(r => r.Purpose == RestorePurpose.Test && r.Status == RunStatus.Succeeded)
                .MaxAsync(r => (DateTimeOffset?)r.StartedAt, cancellationToken),
            await succeeded.Where(b => b.OffsiteCopiedAt == null && b.RemovedAt == null)
                .MinAsync(b => (DateTimeOffset?)b.StartedAt, cancellationToken));

        var restoreRows = await restores.Query().AsNoTracking().OrderByDescending(r => r.StartedAt).Take(ShownRestores)
            .Select(r => new { Run = r, r.BackupRun.FileName }).ToListAsync(cancellationToken);
        var jobRows = await FindShownJobsAsync(cancellationToken);
        var people = restoreRows.Select(r => r.Run.CreatedBy).Concat(jobRows.Select(j => j.CreatedBy)).Distinct().ToList();
        var names = await accounts.Query().Where(a => people.Contains(a.Id))
            .Select(a => new { a.Id, a.DisplayName }).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);

        return new BackupStatusDto(facts.IsSetUp, BackupRule.FindProblems(facts, clock.Now), facts.LastFull, facts.LastLog, facts.LastTest,
            [.. jobRows.Select(j => new BackupJobDto(j.JobType, j.Status.ToString(), (int)j.ProgressPercent, NameOf(j.CreatedBy), j.CreatedAt, j.ErrorMessage))],
            [.. restoreRows.Select(r => new RestoreRunDto(r.Run.Purpose.ToString(), r.Run.Status.ToString(), r.FileName, r.Run.StartedAt,
                r.Run.FinishedAt, r.Run.RestoredTo, r.Run.Notes, NameOf(r.Run.CreatedBy)))],
            await access.IsAllowedAsync([Permissions.BackupRun], cancellationToken));

        string? NameOf(int? id) => id is { } one ? names.GetValueOrDefault(one, "Unknown") : null;
    }

    /// <summary>The newest job of each type, unless all went well: then there is nothing to tell.</summary>
    private async Task<List<BackgroundJob>> FindShownJobsAsync(CancellationToken cancellationToken)
    {
        List<BackgroundJob> shown = [];
        foreach (var type in BackupJobTypes.All)
        {
            var newest = await jobs.Query().AsNoTracking().Where(j => j.JobType == type)
                .OrderByDescending(j => j.CreatedAt).ThenByDescending(j => j.Id).FirstOrDefaultAsync(cancellationToken);
            if (newest is not null && (newest.Status != JobStatus.Completed || newest.ErrorMessage is not null))
                shown.Add(newest);
        }

        return shown;
    }

    public async Task<PagedResult<BackupRunDto>> ListAsync(int page, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.BackupView, cancellationToken);
        var total = await backups.Query().CountAsync(cancellationToken);
        var pageNumber = ListPaging.PageFor(page, total);
        var rows = await backups.Query().AsNoTracking().OrderByDescending(b => b.StartedAt).ThenByDescending(b => b.Id)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
        return new PagedResult<BackupRunDto>([.. rows.Select(ToDto)], pageNumber, PageSize, total);
    }

    public async Task RequestBackupAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.BackupRun, cancellationToken);
        await QueueAsync(BackupJobTypes.Full, cancellationToken);
    }

    public async Task RequestRestoreTestAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.BackupRun, cancellationToken);
        if (!await backups.Query().AnyAsync(b => b.Kind == BackupKind.Full && b.Status == RunStatus.Succeeded && b.RemovedAt == null, cancellationToken))
            throw new BusinessRuleException(RuleId, "There is no full backup to test. Make one first.");
        await QueueAsync(BackupJobTypes.RestoreTest, cancellationToken);
    }

    private async Task QueueAsync(string type, CancellationToken cancellationToken)
    {
        if (!options.Value.IsSetUp)
            throw new BusinessRuleException(RuleId, "No backup folder is set. Set it as docs/operations/backup-and-restore.md describes, and start the site again.");
        if (await jobs.Query().AnyAsync(j => j.JobType == type && (j.Status == JobStatus.Queued || j.Status == JobStatus.Running), cancellationToken))
            throw new BusinessRuleException(RuleId, "This job waits or runs already. Wait until it is completed.");

        await jobs.AddAsync(BackupJobTypes.New(type, auditContext.ActingAppointmentId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BackupRunDto>> ListFullBackupsAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.BackupRun, cancellationToken);
        var rows = await backups.Query().AsNoTracking().Where(b => b.Kind == BackupKind.Full && b.Status != RunStatus.Failed && b.RemovedAt == null)
            .OrderByDescending(b => b.StartedAt).ToListAsync(cancellationToken);
        return [.. rows.Select(ToDto)];
    }

    public async Task RecordRecoveryAsync(RecoveryRecord recovery, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.BackupRun, cancellationToken);
        var backup = await backups.Query().AsNoTracking()
            .SingleOrDefaultAsync(b => b.Id == recovery.BackupRunId && b.Kind == BackupKind.Full && b.Status != RunStatus.Failed, cancellationToken)
            ?? throw new NotFoundException("This full backup does not exist. Choose one from the list.");
        if (recovery.FinishedAt < recovery.StartedAt || recovery.FinishedAt > clock.Now)
            throw new BusinessRuleException(RuleId, "The end of the recovery must be after its start and not in the future. Correct the times.");
        // The form has no seconds. The last transactions may be saved after the recovery started, so the data can be newer than that.
        if (recovery.RestoredTo < backup.StartedAt.AddSeconds(-backup.StartedAt.Second) || recovery.RestoredTo > recovery.FinishedAt)
            throw new BusinessRuleException(RuleId,
                "The data can only reach a time between the start of the backup and the end of the recovery. Correct the time or choose another backup.");

        await restores.AddAsync(new RestoreRun
        {
            BackupRunId = backup.Id,
            Purpose = RestorePurpose.Recovery,
            Status = RunStatus.Succeeded,
            StartedAt = recovery.StartedAt,
            FinishedAt = recovery.FinishedAt,
            RestoredTo = recovery.RestoredTo,
            Notes = recovery.Notes.Trim()
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static BackupRunDto ToDto(BackupRun run) => new(run.Id, run.Kind.ToString(), run.Status.ToString(), run.StartedAt, run.FinishedAt,
        run.FileName, run.SizeBytes, run.KeepAs?.ToString(), run.OffsiteCopiedAt is not null, run.RemovedAt, run.ErrorMessage);
}

/// <summary>The values of <see cref="BackgroundJob.JobType"/> for FR-SEC-13.</summary>
internal static class BackupJobTypes
{
    public const string Full = "Full backup";
    public const string Log = "Log backup";
    public const string RestoreTest = "Restore test";

    public static IReadOnlyList<string> All { get; } = [Full, Log, RestoreTest];

    /// <summary>The key stops a second job of the type while one waits or runs, also from another instance of the site.</summary>
    public static BackgroundJob New(string type, int? actingAppointmentId = null) =>
        new() { JobType = type, DeduplicationKey = type, Status = JobStatus.Queued, ActingAppointmentId = actingAppointmentId };
}
