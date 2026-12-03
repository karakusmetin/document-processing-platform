using System.Diagnostics;
using System.Runtime.CompilerServices;
#if NETSTANDARD2_0
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
#endif

[assembly: InternalsVisibleTo("DocumentProcessing.Converters.Office")]

namespace DocumentProcessing.Infrastructure.ProcessExecution;

internal static class ProcessExecutionCompatibility
{
    internal static void SetArguments(ProcessStartInfo startInfo, IEnumerable<string> arguments)
    {
#if NETSTANDARD2_0
        startInfo.Arguments = string.Join(" ", arguments.Select(QuoteArgument));
#else
        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);
#endif
    }

    internal static async Task WaitForExitAsync(Process process, CancellationToken cancellationToken)
    {
#if NETSTANDARD2_0
        cancellationToken.ThrowIfCancellationRequested();
        TaskCompletionSource<bool> exited = new(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler handler = (_, _) => exited.TrySetResult(true);
        process.Exited += handler;
        try
        {
            process.EnableRaisingEvents = true;
            if (process.HasExited)
                exited.TrySetResult(true);
            using (cancellationToken.Register(() => exited.TrySetCanceled()))
                await exited.Task.ConfigureAwait(false);

            // Also wait for asynchronous stdout/stderr event handlers to drain.
            process.WaitForExit();
        }
        finally
        {
            process.Exited -= handler;
        }
#else
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
#endif
    }

    internal static void KillProcessTree(Process process)
    {
#if NETSTANDARD2_0
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            // taskkill is available on .NET Framework hosts and includes descendants.
            using Process killer = new()
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "taskkill.exe"),
                    Arguments = "/PID " + process.Id + " /T /F",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };
            killer.Start();
            Task<string> output = killer.StandardOutput.ReadToEndAsync();
            Task<string> error = killer.StandardError.ReadToEndAsync();
            killer.WaitForExit();
            output.GetAwaiter().GetResult();
            error.GetAwaiter().GetResult();
            if (killer.ExitCode != 0 && !process.HasExited)
                process.Kill();
            return;
        }

        KillUnixProcessTree(process);
#else
        process.Kill(entireProcessTree: true);
#endif
    }

#if NETSTANDARD2_0
    private static string QuoteArgument(string argument)
    {
        // Follow the CRT argv rules, including quotes and trailing backslashes.
        StringBuilder quoted = new("\"");
        int backslashes = 0;
        foreach (char character in argument)
        {
            if (character == '\\')
            {
                backslashes++;
                continue;
            }
            quoted.Append('\\', character == '"' ? backslashes * 2 + 1 : backslashes);
            quoted.Append(character);
            backslashes = 0;
        }
        quoted.Append('\\', backslashes * 2);
        return quoted.Append('"').ToString();
    }

    private static void KillUnixProcessTree(Process process)
    {
        using Process snapshot = new()
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "/bin/ps",
                Arguments = "-e -o pid= -o ppid=",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            }
        };
        snapshot.Start();
        string listing = snapshot.StandardOutput.ReadToEnd();
        snapshot.WaitForExit();
        if (snapshot.ExitCode != 0)
            throw new InvalidOperationException("Unable to enumerate the process tree.");

        Dictionary<int, List<int>> children = new();
        foreach (string line in listing.Split('\n'))
        {
            string[] columns = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (columns.Length != 2 || !int.TryParse(columns[0], out int pid) || !int.TryParse(columns[1], out int parent))
                continue;
            if (!children.TryGetValue(parent, out List<int>? descendants))
                children[parent] = descendants = new List<int>();
            descendants.Add(pid);
        }

        List<int> tree = new() { process.Id };
        HashSet<int> seen = new(tree);
        for (int index = 0; index < tree.Count; index++)
        {
            if (children.TryGetValue(tree[index], out List<int>? descendants))
                foreach (int pid in descendants)
                    if (seen.Add(pid))
                        tree.Add(pid);
        }
        // Kill leaves before their parents so they cannot be orphaned first.
        for (int index = tree.Count - 1; index > 0; index--)
        {
            try
            {
                using Process child = Process.GetProcessById(tree[index]);
                child.Kill();
            }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 3) { }
        }
        if (!process.HasExited)
            process.Kill();
    }
#endif
}
