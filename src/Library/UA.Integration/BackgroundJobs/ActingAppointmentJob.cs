using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Administration;

namespace UA.Integration.BackgroundJobs;

/// <summary>
/// Announces acting appointments that started or ended (FR-SEC-05, ADR-0007). The role itself follows the dates and does
/// not need this job.
/// </summary>
internal sealed partial class ActingAppointmentJob(
    IServiceScopeFactory scopeFactory, ILogger<ActingAppointmentJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await NotifyAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping.
        }
    }

    private async Task NotifyAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IActingAppointmentNoticeService>().NotifyAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception);
        }
    }

    [LoggerMessage(LogLevel.Error, "The acting appointments could not be announced; it is tried again.")]
    private partial void LogFailure(Exception exception);
}
