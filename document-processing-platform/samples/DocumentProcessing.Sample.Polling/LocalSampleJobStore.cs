using DocumentProcessing.Core.Models;
using DocumentProcessing.Polling;
using Microsoft.Extensions.Hosting;

namespace DocumentProcessing.Sample.Polling;

internal sealed class LocalSampleJobStore(
    IEnumerable<string> fileNames,
    IHostApplicationLifetime lifetime) : IConversionJobStore
{
    private readonly Queue<string> _pending = new(fileNames);
    private ClaimedConversionJob? _activeClaim;

    public int SuccessCount { get; private set; }

    public Task<ClaimedConversionJob?> TryClaimAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_pending.TryDequeue(out string? fileName))
        {
            lifetime.StopApplication();
            return Task.FromResult<ClaimedConversionJob?>(null);
        }

        Guid jobId = Guid.NewGuid();
        ConversionRequest request = new()
        {
            JobId = jobId,
            CorrelationId = jobId.ToString("N"),
            SourceReference = $"local:/{Uri.EscapeDataString(fileName)}",
            SourceFileName = fileName,
            Profile = "default",
            Attempt = 1
        };

        _activeClaim = new(request, request.CorrelationId);
        return Task.FromResult<ClaimedConversionJob?>(_activeClaim);
    }

    public Task SaveResultAsync(
        ClaimedConversionJob job,
        ConversionExecutionResult result,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_activeClaim != job)
        {
            return Task.CompletedTask;
        }

        _activeClaim = null;
        if (result.IsSuccess)
        {
            Console.WriteLine($"{job.Request.SourceFileName} {result.OutputReference} {result.OutputSize} B");
            SuccessCount++;
        }
        else
        {
            Console.Error.WriteLine($"{job.Request.SourceFileName} {result.ErrorCode}: {result.ErrorMessage}");
        }

        return Task.CompletedTask;
    }
}
