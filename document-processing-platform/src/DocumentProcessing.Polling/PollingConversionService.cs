using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DocumentProcessing.Polling;

internal sealed class PollingConversionService(
    IConversionJobStore jobStore,
    IConversionOrchestrator orchestrator,
    TimeSpan pollInterval,
    ILogger<PollingConversionService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            ClaimedConversionJob? job = null;
            try
            {
                job = await jobStore.TryClaimAsync(stoppingToken);
                if (job is not null)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    ConversionExecutionResult result = await orchestrator.ExecuteAsync(job.Request, stoppingToken);
                    stoppingToken.ThrowIfCancellationRequested();
                    await jobStore.SaveResultAsync(job, result, stoppingToken);
                    continue;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Polling cycle failed for conversion job {JobId}", job?.Request.JobId);
            }

            await Task.Delay(pollInterval, stoppingToken);
        }
    }
}
