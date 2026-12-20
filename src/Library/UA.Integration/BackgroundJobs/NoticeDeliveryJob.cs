using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Administration;

namespace UA.Integration.BackgroundJobs;

/// <summary>Queues the messages of published notices (FR-SEC-10, SR-15, ADR-0007).</summary>
internal sealed partial class NoticeDeliveryJob(
    IServiceScopeFactory scopeFactory, ILogger<NoticeDeliveryJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await DeliverAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping.
        }
    }

    private async Task DeliverAsync(CancellationToken stoppingToken)
    {
        try
        {
            int count;
            do
            {
                // A scope per batch: the database context of a long delivery would grow with every message.
                await using var scope = scopeFactory.CreateAsyncScope();
                count = await scope.ServiceProvider.GetRequiredService<INoticeDeliveryService>().DeliverAsync(stoppingToken);
            }
            while (count > 0);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception);
        }
    }

    [LoggerMessage(LogLevel.Error, "The notices could not be sent; it is tried again.")]
    private partial void LogFailure(Exception exception);
}
