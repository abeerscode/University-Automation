using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;

namespace UA.Integration.BackgroundJobs;

/// <summary>
/// Makes the daily and hourly backups and those a person asked for (FR-SEC-13, ADR-0007). The lanes run side by side: a long
/// restore test or a slow off-site copy must not delay the hourly log backup.
/// </summary>
internal sealed partial class BackupJob(IServiceScopeFactory scopeFactory, ILogger<BackupJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(20);

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enum.GetValues<BackupLane>().Select(lane => RunLaneAsync(lane, stoppingToken)));

    private async Task RunLaneAsync(BackupLane lane, CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await RunAsync(lane, stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping. The next start finds the job without a heartbeat and marks it as failed.
        }
    }

    private async Task RunAsync(BackupLane lane, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            if (await scope.ServiceProvider.GetRequiredService<IBackupJobService>().RunAsync(lane, stoppingToken) is { } problem)
                LogProblem(lane, problem);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception, lane);
        }
    }

    [LoggerMessage(LogLevel.Error, "Backup work failed ({Lane}): {Problem}")]
    private partial void LogProblem(BackupLane lane, string problem);

    [LoggerMessage(LogLevel.Error, "The backup work ({Lane}) stopped; it is tried again.")]
    private partial void LogFailure(Exception exception, BackupLane lane);
}
