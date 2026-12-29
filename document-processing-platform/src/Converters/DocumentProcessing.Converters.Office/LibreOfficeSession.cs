using System.Diagnostics;
using System.Text;
using System.Text.Json;
using DocumentProcessing.Converters.Office.Options;
using DocumentProcessing.Core.Errors;
using DocumentProcessing.Core.Models;
using DocumentProcessing.Infrastructure.ProcessExecution;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DocumentProcessing.Converters.Office;

internal sealed class LibreOfficeSession(IOptions<LibreOfficeOptions> options) : IHostedService, IDisposable
{
    private readonly LibreOfficeOptions _options = options.Value;
    private readonly SemaphoreSlim _gate = new(1);
    private readonly CancellationTokenSource _shutdown = new();
    private Process? _office;
    private Process? _bridge;
    private string? _sessionDirectory;
    private bool _disposed;

    // Only inspected for an idle slot while its pool holds the slot lock.
    internal bool IsRunning => _office is { HasExited: false } && _bridge is { HasExited: false };

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.UsePersistentProcess)
            return;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            await EnsureRunningAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
#if NETSTANDARD2_0
        _shutdown.Cancel();
#else
        await _shutdown.CancelAsync();
#endif
        await _gate.WaitAsync(cancellationToken);
        try
        {
            Reset();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ConvertAsync(string inputFile, string outputFile, string filter, CancellationToken cancellationToken)
    {
        using CancellationTokenSource operation =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdown.Token);
        await _gate.WaitAsync(operation.Token);
        try
        {
            await EnsureRunningAsync(operation.Token);
            using CancellationTokenSource job = CancellationTokenSource.CreateLinkedTokenSource(operation.Token);
            job.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
            Process bridge = _bridge!;
            string command = JsonSerializer.Serialize(new[] { inputFile, outputFile, filter });
#if NETSTANDARD2_0
            // Write explicit UTF-8 bytes: .NET Framework cannot configure StandardInputEncoding.
            byte[] commandBytes = Encoding.UTF8.GetBytes(command + "\n");
            await bridge.StandardInput.BaseStream.WriteAsync(commandBytes, 0, commandBytes.Length, job.Token);
            await bridge.StandardInput.BaseStream.FlushAsync(job.Token);
            string? response = await ReadLineAsync(bridge.StandardOutput, job.Token);
#else
            await bridge.StandardInput.WriteLineAsync(command.AsMemory(), job.Token);
            await bridge.StandardInput.FlushAsync(job.Token);
            string? response = await bridge.StandardOutput.ReadLineAsync(job.Token);
#endif
            if (response == "ok-reset")
                Reset();
            else if (response != "ok")
            {
                throw new ConverterOperationException(
                    response == "invalid-input" ? ConversionErrorCodes.SourceFileCorrupted : ConversionErrorCodes.EngineCrashed,
                    response == "invalid-input"
                        ? "LibreOffice kaynak belgeyi açamadı."
                        : "LibreOffice oturumu PDF üretemedi.");
            }
        }
        catch (OperationCanceledException) when (!operation.IsCancellationRequested)
        {
            Reset();
            throw new ConverterOperationException(
                ConversionErrorCodes.ConversionTimeout, "LibreOffice dönüşümü zaman aşımına uğradı.");
        }
        catch (IOException ex)
        {
            Reset();
            throw new ConverterOperationException(
                ConversionErrorCodes.EngineCrashed, "LibreOffice oturumuyla iletişim kesildi.", ex);
        }
        catch (ConverterOperationException ex) when (ex.ErrorCode == ConversionErrorCodes.SourceFileCorrupted)
        {
            throw;
        }
        catch
        {
            Reset();
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task EnsureRunningAsync(CancellationToken cancellationToken)
    {
        if (_office is { HasExited: false } && _bridge is { HasExited: false })
            return;

        Reset();
        (string executable, string template) = OfficeConverter.ResolveRuntime(_options);
        string python = Path.Combine(Path.GetDirectoryName(executable)!, "python.exe");
        if (!File.Exists(python))
        {
            throw new ConverterOperationException(
                ConversionErrorCodes.RuntimeNotFound, "Sürekli LibreOffice modu için paket içindeki python.exe gerekli.");
        }

        _sessionDirectory = Path.Combine(OfficeConverter.GetWorkspaceRoot(_options), Guid.NewGuid().ToString("N"));
        string profile = Path.Combine(_sessionDirectory, "profile");
        string pipe = $"pipe,name=dpp{Guid.NewGuid():N};urp;";
        using CancellationTokenSource startup = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        startup.CancelAfter(TimeSpan.FromSeconds(_options.StartupTimeoutSeconds));

        try
        {
            OfficeConverter.ExtractProfileTemplate(template, profile, startup.Token);
            _office = StartProcess(executable,
                [.. OfficeConverter.HeadlessArguments, $"-env:UserInstallation={new Uri(profile).AbsoluteUri}",
                    $"--accept={pipe}StarOffice.ServiceManager"], protocol: false);
            _bridge = StartProcess(python,
                ["-u", "-X", "utf8", "-c", ReadBridge(), $"uno:{pipe}StarOffice.ComponentContext"], protocol: true);
#if NETSTANDARD2_0
            string? ready = await ReadLineAsync(_bridge.StandardOutput, startup.Token);
#else
            string? ready = await _bridge.StandardOutput.ReadLineAsync(startup.Token);
#endif
            if (ready != "ready" || _office.HasExited)
                throw new InvalidOperationException("LibreOffice UNO oturumu hazır değil.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            Reset();
            throw new ConverterOperationException(
                ConversionErrorCodes.ConversionTimeout, "LibreOffice oturumu başlatılırken zaman aşımına uğradı.");
        }
        catch (Exception ex) when (ex is not ConverterOperationException and not OperationCanceledException)
        {
            Reset();
            throw new ConverterOperationException(
                ConversionErrorCodes.ProcessStartFailed, "LibreOffice oturumu başlatılamadı.", ex);
        }
        catch
        {
            Reset();
            throw;
        }
    }

    private static Process StartProcess(string executable, string[] arguments, bool protocol)
    {
        ProcessStartInfo startInfo = new(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = protocol,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        if (protocol)
        {
#if !NETSTANDARD2_0
            startInfo.StandardInputEncoding = new UTF8Encoding(false);
#endif
            startInfo.StandardOutputEncoding = Encoding.UTF8;
        }
        ProcessExecutionCompatibility.SetArguments(startInfo, arguments);

        Process process = new() { StartInfo = startInfo };
        try
        {
            process.Start();
            process.BeginErrorReadLine();
            if (!protocol)
                process.BeginOutputReadLine();
            return process;
        }
        catch
        {
            process.Dispose();
            throw;
        }
    }

    private static string ReadBridge()
    {
        using Stream script = typeof(LibreOfficeSession).Assembly
            .GetManifestResourceStream("LibreOfficeBridge.py")!;
        using StreamReader reader = new(script);
        return reader.ReadToEnd();
    }

    private void Reset()
    {
        StopProcess(_bridge);
        StopProcess(_office);
        _bridge = null;
        _office = null;
        if (_sessionDirectory is not null)
            OfficeConverter.TryDeleteDirectory(_sessionDirectory);
        _sessionDirectory = null;
    }

    private static void StopProcess(Process? process)
    {
        if (process is null)
            return;
        using (process)
        {
            try
            {
                if (!process.HasExited)
                    ProcessExecutionCompatibility.KillProcessTree(process);
                process.WaitForExit(5000);
            }
            catch (InvalidOperationException)
            {
                // The process may exit between checking its state and sending the kill request.
            }
        }
    }

#if NETSTANDARD2_0
    private static async Task<string?> ReadLineAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Task<string?> read = reader.ReadLineAsync();
        TaskCompletionSource<bool> cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using (cancellationToken.Register(() => cancelled.TrySetResult(true)))
        {
            if (await Task.WhenAny(read, cancelled.Task).ConfigureAwait(false) != read)
            {
                // The caller resets the session, closing the pipe to finish the pending read.
                // Observe a resulting I/O failure even after cancellation has been returned.
                _ = read.ContinueWith(task => { _ = task.Exception; }, CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
                cancellationToken.ThrowIfCancellationRequested();
            }
            return await read.ConfigureAwait(false);
        }
    }
#endif

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _shutdown.Cancel();
        _gate.Wait();
        try
        {
            Reset();
        }
        finally
        {
            _gate.Release();
            _shutdown.Dispose();
        }
    }
}
