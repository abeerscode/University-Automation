using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Common;

namespace UA.Integration.BackgroundJobs;

/// <summary>Sends the queued emails and SMS (NFR-INT-07, ADR-0007).</summary>
internal sealed partial class NotificationQueueJob(
    IServiceScopeFactory scopeFactory, ILogger<NotificationQueueJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await DispatchAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping.
        }
    }

    private async Task DispatchAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<INotificationDispatchService>().DispatchDueAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            // For example the database is down. The queue is kept there, so the next round goes on.
            LogFailure(exception);
        }
    }

    [LoggerMessage(LogLevel.Error, "The notification queue could not be processed; it is tried again.")]
    private partial void LogFailure(Exception exception);
}
