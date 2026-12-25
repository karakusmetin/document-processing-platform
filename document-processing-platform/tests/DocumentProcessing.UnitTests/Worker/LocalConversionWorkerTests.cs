using System.Diagnostics;
using System.Text;
using System.Text.Json;
using DocumentProcessing.Worker.Consumers;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using Xunit;

namespace DocumentProcessing.UnitTests.Worker;

public sealed class LocalConversionWorkerTests
{
    [Fact]
    public async Task Local_mode_serves_successive_requests_until_stdin_closes()
    {
        string workspace = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Guid pdfJob = Guid.NewGuid();
        Guid textJob = Guid.NewGuid();
        string pdfSource = CreateInputPath(workspace, pdfJob);
        using (PdfDocument input = new())
        {
            PdfPage page = input.AddPage();
            page.Width = XUnit.FromPoint(200);
            page.Height = XUnit.FromPoint(300);
            page.Rotate = 90;
            input.Save(pdfSource);
        }
        await File.WriteAllTextAsync(CreateInputPath(workspace, textJob), "Yerel dosya");

        ProcessStartInfo startInfo = new(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false)
        };
        startInfo.ArgumentList.Add(typeof(ConversionRequestMessageHandler).Assembly.Location);
        startInfo.Environment["Worker__Mode"] = "Local";
        startInfo.Environment["DOTNET_ENVIRONMENT"] = "LocalConversion";
        startInfo.Environment["LocalConversion__WorkspaceRoot"] = workspace;
        startInfo.Environment["LibreOffice__UsePersistentProcess"] = "false";
        startInfo.Environment["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information";

        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(30));
        using Process process = Process.Start(startInfo)!;
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        try
        {
            string? ready = await process.StandardOutput.ReadLineAsync(timeout.Token);
            Assert.True(ready == """{"Ready":true}""",
                ready is null ? await stderr.WaitAsync(timeout.Token) : $"Unexpected first line: {ready}");

            Guid missingJob = Guid.NewGuid();
            CreateInputPath(workspace, missingJob);
            JsonElement failure = await RequestAsync(missingJob, "eksik.txt");
            Assert.Equal(missingJob, failure.GetProperty("JobId").GetGuid());
            Assert.False(failure.GetProperty("IsSuccess").GetBoolean());
            Assert.Equal("SOURCE_NOT_FOUND", failure.GetProperty("ErrorCode").GetString());
            Assert.False(failure.GetProperty("Retryable").GetBoolean());
            Assert.Equal(0, failure.GetProperty("Pages").GetArrayLength());

            JsonElement pdf = await RequestAsync(pdfJob, "örnek.pdf");
            Assert.Equal("pdf-pass-through", pdf.GetProperty("Provider").GetString());
            JsonElement page = Assert.Single(pdf.GetProperty("Pages").EnumerateArray());
            Assert.Equal(1, page.GetProperty("Number").GetInt32());
            Assert.Equal(300, page.GetProperty("Width").GetInt32());
            Assert.Equal(200, page.GetProperty("Height").GetInt32());
            Assert.Equal(90, page.GetProperty("Rotation").GetInt32());
            CheckSuccess(pdfJob, pdf);

            JsonElement text = await RequestAsync(textJob, "örnek.txt");
            Assert.Equal(1, text.GetProperty("Pages").GetArrayLength());
            CheckSuccess(textJob, text);

            process.StandardInput.Close();
            Assert.Null(await process.StandardOutput.ReadLineAsync(timeout.Token));
            await process.WaitForExitAsync(timeout.Token);
            string logs = await stderr;
            Assert.True(process.ExitCode == 0, logs);
            Assert.Contains("Application started", logs);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
            Directory.Delete(workspace, recursive: true);
        }

        async Task<JsonElement> RequestAsync(Guid id, string sourceFileName)
        {
            await process.StandardInput.WriteLineAsync(
                JsonSerializer.Serialize(new { JobId = id, SourceFileName = sourceFileName }).AsMemory(), timeout.Token);
            await process.StandardInput.FlushAsync(timeout.Token);
            string? response = await process.StandardOutput.ReadLineAsync(timeout.Token);
            Assert.NotNull(response);
            using JsonDocument document = JsonDocument.Parse(response);
            return document.RootElement.Clone();
        }

        void CheckSuccess(Guid id, JsonElement response)
        {
            Assert.Equal(id, response.GetProperty("JobId").GetGuid());
            Assert.True(response.GetProperty("IsSuccess").GetBoolean(), response.GetRawText());
            string output = Path.Combine(workspace, "output", id.ToString("N"), "display.pdf");
            Assert.True(File.Exists(output));
        }
    }

    private static string CreateInputPath(string workspace, Guid jobId)
    {
        string directory = Path.Combine(workspace, "input", jobId.ToString("N"));
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, "source");
    }
}
