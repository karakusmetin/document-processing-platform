using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using DocumentProcessing.Polling;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DocumentProcessing.UnitTests.Worker;

public sealed class PollingConversionServiceTests
{
    private static readonly ConversionRequest Request = new()
    {
        JobId = Guid.NewGuid(),
        CorrelationId = "test",
        SourceReference = "local:/test.docx",
        SourceFileName = "test.docx",
        Profile = "default",
        Attempt = 2
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Saves_orchestrator_result_with_original_claim(bool success)
    {
        ClaimedConversionJob claim = new(Request, "lease-token");
        ConversionExecutionResult result = success
            ? ConversionExecutionResult.Success("display.pdf", 100, "hash", "test")
            : ConversionExecutionResult.Failure("engine-busy", "Busy", true, "convert");
        TaskCompletionSource<(ClaimedConversionJob, ConversionExecutionResult)> saved =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        StubJobStore jobStore = new(claim, (job, outcome) => saved.SetResult((job, outcome)));
        StubOrchestrator orchestrator = new((request, _) =>
        {
            Assert.Same(Request, request);
            return Task.FromResult(result);
        });

        using IHost service = BuildHost(jobStore, orchestrator);
        await service.StartAsync(CancellationToken.None);
        try
        {
            var (savedClaim, savedResult) = await saved.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
            Assert.Same(claim, savedClaim);
            Assert.Same(result, savedResult);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Stopping_during_conversion_leaves_claim_for_recovery()
    {
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        StubJobStore jobStore = new(new ClaimedConversionJob(Request, "lease-token"), (_, _) => { });
        StubOrchestrator orchestrator = new(async (_, cancellationToken) =>
        {
            started.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("The conversion should have been cancelled.");
        });

        using IHost service = BuildHost(jobStore, orchestrator);
        await service.StartAsync(CancellationToken.None);
        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }

        Assert.Equal(0, jobStore.SaveCount);
    }

    private static IHost BuildHost(IConversionJobStore jobStore, IConversionOrchestrator orchestrator)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        builder.Services.AddSingleton(jobStore);
        builder.Services.AddSingleton(orchestrator);
        builder.Services.AddPollingConversion(TimeSpan.FromMilliseconds(10));
        return builder.Build();
    }

    private sealed class StubJobStore(
        ClaimedConversionJob job,
        Action<ClaimedConversionJob, ConversionExecutionResult> save) : IConversionJobStore
    {
        private ClaimedConversionJob? _job = job;

        public int SaveCount { get; private set; }

        public Task<ClaimedConversionJob?> TryClaimAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Interlocked.Exchange(ref _job, null));

        public Task SaveResultAsync(
            ClaimedConversionJob claim,
            ConversionExecutionResult result,
            CancellationToken cancellationToken)
        {
            SaveCount++;
            save(claim, result);
            return Task.CompletedTask;
        }
    }

    private sealed class StubOrchestrator(
        Func<ConversionRequest, CancellationToken, Task<ConversionExecutionResult>> execute) : IConversionOrchestrator
    {
        public Task<ConversionExecutionResult> ExecuteAsync(
            ConversionRequest request, CancellationToken cancellationToken) => execute(request, cancellationToken);
    }
}
