using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Finance;

namespace UA.Integration.BackgroundJobs;

/// <summary>Reminds students of the dues whose date is near (Section 12.2, ADR-0007).</summary>
internal sealed partial class DueReminderJob(IServiceScopeFactory scopeFactory, ILogger<DueReminderJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await RemindAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping.
        }
    }

    private async Task RemindAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var told = await scope.ServiceProvider.GetRequiredService<IDueReminderService>().RemindAsync(stoppingToken);
            if (told > 0)
                LogTold(told);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception);
        }
    }

    [LoggerMessage(LogLevel.Information, "{Count} reminders of a due date were queued.")]
    private partial void LogTold(int count);

    [LoggerMessage(LogLevel.Error, "The reminders of due dates could not be queued; it is tried again.")]
    private partial void LogFailure(Exception exception);
}
