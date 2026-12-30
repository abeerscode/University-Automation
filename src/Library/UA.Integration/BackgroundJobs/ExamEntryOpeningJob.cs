using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Examinations;

namespace UA.Integration.BackgroundJobs;

/// <summary>Tells students that the exam entry form is open (FR-EXM-04, Section 12.2, ADR-0007).</summary>
internal sealed partial class ExamEntryOpeningJob(IServiceScopeFactory scopeFactory, ILogger<ExamEntryOpeningJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await TellAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping.
        }
    }

    private async Task TellAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var told = await scope.ServiceProvider.GetRequiredService<IExamEntryOpeningService>().TellAsync(stoppingToken);
            if (told > 0)
                LogTold(told);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception);
        }
    }

    [LoggerMessage(LogLevel.Information, "{Count} students were told that the exam entry form is open.")]
    private partial void LogTold(int count);

    [LoggerMessage(LogLevel.Error, "The messages about the exam entry form could not be queued; it is tried again.")]
    private partial void LogFailure(Exception exception);
}
