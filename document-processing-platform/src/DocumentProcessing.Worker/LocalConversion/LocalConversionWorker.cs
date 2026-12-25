using System.Text;
using System.Text.Json;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Errors;
using DocumentProcessing.Core.Models;

namespace DocumentProcessing.Worker.LocalConversion;

internal sealed class LocalConversionWorker(
    IConversionOrchestrator orchestrator,
    IPdfMetadataReader pdfMetadataReader,
    ILogger<LocalConversionWorker> logger)
{
    public async Task RunAsync(string workspace, CancellationToken stopping)
    {
        UTF8Encoding encoding = new(encoderShouldEmitUTF8Identifier: false);
        using StreamReader input = new(Console.OpenStandardInput(), encoding);
        await using StreamWriter output = new(Console.OpenStandardOutput(), encoding);
        await output.WriteLineAsync("""{"Ready":true}""".AsMemory(), stopping);
        await output.FlushAsync(stopping);

        while (await input.ReadLineAsync(stopping) is { } line)
        {
            LocalResponse response = await ConvertAsync(workspace, line, stopping);
            await output.WriteLineAsync(JsonSerializer.Serialize(response).AsMemory(), stopping);
            await output.FlushAsync(stopping);
        }
    }

    private async Task<LocalResponse> ConvertAsync(string workspace, string line, CancellationToken stopping)
    {
        LocalRequest? request;
        try
        {
            request = JsonSerializer.Deserialize<LocalRequest>(line);
        }
        catch (JsonException)
        {
            return InvalidRequest(Guid.Empty);
        }

        if (request is null || request.JobId == Guid.Empty || string.IsNullOrWhiteSpace(request.SourceFileName))
            return InvalidRequest(request?.JobId ?? Guid.Empty);

        Guid jobId = request.JobId;
        ConversionExecutionResult result = await orchestrator.ExecuteAsync(new ConversionRequest
        {
            JobId = jobId,
            CorrelationId = jobId.ToString("D"),
            SourceReference = $"local:///{jobId:N}/source",
            SourceFileName = request.SourceFileName,
            Profile = "default",
            Attempt = 1
        }, stopping);

        if (!result.IsSuccess)
            return new LocalResponse(jobId, false, result.ErrorCode, result.ErrorMessage, result.Retryable, [], result.Provider);

        string output = Path.Combine(workspace, "output", jobId.ToString("N"), "display.pdf");
        try
        {
            using Stream pdf = File.OpenRead(output);
            IReadOnlyList<PdfPageInfo> pages = pdfMetadataReader.ReadPages(pdf, stopping);
            return new LocalResponse(jobId, true, null, null, false, pages, result.Provider);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not read the display PDF for local job {JobId}", jobId);
            return new LocalResponse(jobId, false, ConversionErrorCodes.ConversionOutputInvalid,
                "The display PDF could not be read.", false, [], result.Provider);
        }
    }

    private static LocalResponse InvalidRequest(Guid jobId) => new(
        jobId, false, ConversionErrorCodes.InvalidRequest, "JobId and SourceFileName are required.", false, [], null);

    private sealed record LocalRequest(Guid JobId, string? SourceFileName);

    private sealed record LocalResponse(
        Guid JobId,
        bool IsSuccess,
        string? ErrorCode,
        string? ErrorMessage,
        bool Retryable,
        IReadOnlyList<PdfPageInfo> Pages,
        string? Provider);
}
