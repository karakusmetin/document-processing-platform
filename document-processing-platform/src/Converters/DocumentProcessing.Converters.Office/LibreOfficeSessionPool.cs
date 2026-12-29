using DocumentProcessing.Converters.Office.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DocumentProcessing.Converters.Office;

internal sealed class LibreOfficeSessionPool : IHostedService, IDisposable, IOfficeSessionCapacity
{
    private sealed class Slot
    {
        public LibreOfficeSession? Session;
        public bool Busy;
        public DateTime Returned;
    }

    private readonly IOptions<LibreOfficeOptions> _options;
    private readonly Slot[] _slots;
    private readonly SemaphoreSlim _available;
    private readonly CancellationTokenSource _shutdown = new();
    private readonly CancellationToken _stopping;
    private Timer? _timer;
    private int _disposed;

    public LibreOfficeSessionPool(IOptions<LibreOfficeOptions> options)
    {
        _options = options;
        _slots = Enumerable.Range(0, options.Value.MaxSessions).Select(_ => new Slot()).ToArray();
        _available = new SemaphoreSlim(_slots.Length, _slots.Length);
        _stopping = _shutdown.Token;
    }

    public OfficeAvailability GetAvailability(int outstanding = 0)
    {
        if (outstanding < 0) throw new ArgumentOutOfRangeException(nameof(outstanding));
        if (!_options.Value.UsePersistentProcess) return OfficeAvailability.Available;
        lock (_slots)
        {
            if (_stopping.IsCancellationRequested || outstanding >= _slots.Length)
                return OfficeAvailability.Full;

            int busy = 0, idle = 0;
            foreach (var slot in _slots)
            {
                if (slot.Busy) busy++;
                else if (slot.Session?.IsRunning == true) idle++;
            }
            // The caller may have dispatched work still fetching input, before RunAsync.
            int committed = Math.Max(busy, outstanding);
            if (committed >= _slots.Length) return OfficeAvailability.Full;
            return committed < busy + idle ? OfficeAvailability.Available : OfficeAvailability.CanExpand;
        }
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var settings = _options.Value;
        if (!settings.UsePersistentProcess)
            return;

        for (int i = 0; i < settings.MinSessions; i++)
        {
            var session = _slots[i].Session ??= new LibreOfficeSession(_options);
            await session.StartAsync(cancellationToken).ConfigureAwait(false);
        }
        if (_slots.Length > settings.MinSessions)
            _timer ??= new Timer(_ => Trim(DateTime.UtcNow), null, 30000, 30000);
    }

    public Task ConvertAsync(string input, string output, string filter, CancellationToken token) =>
        RunAsync((session, ct) => session.ConvertAsync(input, output, filter, ct), token);

    internal async Task RunAsync(Func<LibreOfficeSession, CancellationToken, Task> action, CancellationToken token)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _stopping);
        await _available.WaitAsync(linked.Token).ConfigureAwait(false);
        Slot? slot = null;
        try
        {
            LibreOfficeSession session;
            lock (_slots)
            {
                linked.Token.ThrowIfCancellationRequested();
                // Prefer lower indexes so burst sessions can stay idle and expire.
                slot = _slots.First(s => !s.Busy);
                slot.Busy = true;
                session = slot.Session ??= new LibreOfficeSession(_options);
            }
            await action(session, linked.Token).ConfigureAwait(false);
        }
        finally
        {
            lock (_slots)
            {
                if (slot != null)
                {
                    slot.Returned = DateTime.UtcNow;
                    slot.Busy = false;
                    if (_stopping.IsCancellationRequested)
                        Close(slot);
                }
            }
            _available.Release();
        }
    }

    internal void Trim(DateTime now)
    {
        lock (_slots)
        {
            for (int i = _options.Value.MinSessions; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (!slot.Busy && slot.Session != null &&
                    (now - slot.Returned).TotalMinutes >= _options.Value.IdleTimeoutMinutes)
                    Close(slot);
            }
        }
    }

    private static void Close(Slot slot)
    {
        slot.Session?.Dispose();
        slot.Session = null;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Dispose();
        int acquired = 0;
        try
        {
            while (acquired < _slots.Length)
            {
                await _available.WaitAsync(cancellationToken).ConfigureAwait(false);
                acquired++;
            }
        }
        finally
        {
            if (acquired > 0)
                _available.Release(acquired);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;
        _timer?.Dispose();
        _shutdown.Cancel();
        lock (_slots)
        {
            foreach (var slot in _slots)
                if (!slot.Busy)
                    Close(slot);
        }
        _shutdown.Dispose();
    }
}
