using DocumentProcessing.Converters.Office;
using DocumentProcessing.Converters.Office.Options;
using Microsoft.Extensions.Options;
using Xunit;

namespace DocumentProcessing.UnitTests;

public sealed class LibreOfficeSessionPoolTests
{
    private static LibreOfficeSessionPool Create(int max = 2) =>
        new(Options.Create(new LibreOfficeOptions { MaxSessions = max }));

    [Fact]
    public async Task AvailabilityCountsReservedAndBusyJobsWithoutDoubleCounting()
    {
        using var pool = new LibreOfficeSessionPool(Options.Create(new LibreOfficeOptions
        {
            UsePersistentProcess = true, MaxSessions = 2
        }));
        Assert.Equal(OfficeAvailability.CanExpand, pool.GetAvailability());
        Assert.Equal(OfficeAvailability.Full, pool.GetAvailability(2));
        await pool.RunAsync(async (_, ct) =>
        {
            Assert.Equal(OfficeAvailability.CanExpand, pool.GetAvailability(1));
            await pool.RunAsync((_, _) =>
            {
                Assert.Equal(OfficeAvailability.Full, pool.GetAvailability());
                return Task.CompletedTask;
            }, ct);
        }, default);
        Assert.Equal(OfficeAvailability.CanExpand, pool.GetAvailability());
    }

    [Fact]
    public async Task FourRequestsShareTwoDistinctSessionsAndCancelledWaiterDoesNotLeakCapacity()
    {
        using var pool = Create();
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var active = new HashSet<LibreOfficeSession>();
        async Task Hold(LibreOfficeSession session, CancellationToken token)
        {
            lock (active) Assert.True(active.Add(session));
            await release.Task.WaitAsync(token);
            lock (active) Assert.True(active.Remove(session));
        }

        var requests = Enumerable.Range(0, 4).Select(_ => pool.RunAsync(Hold, default)).ToArray();
        Assert.Equal(2, active.Count);
        using var cancel = new CancellationTokenSource();
        var waiting = pool.RunAsync(Hold, cancel.Token);
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        release.SetResult(true);
        await Task.WhenAll(requests).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Empty(active);
    }

    [Fact]
    public async Task TrimOnlyReplacesIdleBurstSession()
    {
        using var pool = Create();
        LibreOfficeSession? first = null, second = null;
        await pool.RunAsync(async (warm, ct) =>
        {
            first = warm;
            await pool.RunAsync((burst, _) =>
            {
                second = burst;
                pool.Trim(DateTime.UtcNow.AddMinutes(11));
                return Task.CompletedTask;
            }, ct);
            await pool.RunAsync((burst, _) =>
            {
                Assert.Same(second, burst);
                return Task.CompletedTask;
            }, ct);
            pool.Trim(DateTime.UtcNow.AddMinutes(11));
            await pool.RunAsync((burst, _) =>
            {
                Assert.NotSame(second, burst);
                return Task.CompletedTask;
            }, ct);
        }, default);
        await pool.RunAsync((warm, _) =>
        {
            Assert.Same(first, warm);
            return Task.CompletedTask;
        }, default);
    }

    [Fact]
    public async Task SingleSessionRecoversAfterErrorAndStopCancelsActiveAndWaitingCalls()
    {
        using var pool = Create(1);
        await Assert.ThrowsAsync<IOException>(() => pool.RunAsync((_, _) => throw new IOException(), default));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var active = pool.RunAsync((_, ct) => Task.Delay(Timeout.Infinite, ct), default);
        var pending = pool.RunAsync((_, _) => Task.CompletedTask, default);
        await pool.StopAsync(timeout.Token);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => active);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }
}
