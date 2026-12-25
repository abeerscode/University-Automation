using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Academics;

namespace UA.Integration.BackgroundJobs;

/// <summary>Makes the batches of the new year in January, when the Registrar has not made them before (FR-ACA-06, ADR-0007).</summary>
internal sealed partial class YearlyBatchJob(IServiceScopeFactory scopeFactory, ILogger<YearlyBatchJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await CreateAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The site is stopping.
        }
    }

    private async Task CreateAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<IYearlyBatchService>().CreateDueAsync(stoppingToken);
            if (result.Made > 0)
                LogMade(result.Made);
            foreach (var problem in result.Problems)
                LogProblem(problem);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailure(exception);
        }
    }

    [LoggerMessage(LogLevel.Information, "{Count} batches of the new year were made.")]
    private partial void LogMade(int count);

    [LoggerMessage(LogLevel.Warning, "A batch of the new year is missing. {Problem}")]
    private partial void LogProblem(string problem);

    [LoggerMessage(LogLevel.Error, "The batches of the new year could not be made; it is tried again.")]
    private partial void LogFailure(Exception exception);
}
