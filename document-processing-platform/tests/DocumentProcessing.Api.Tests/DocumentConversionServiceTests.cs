using DocumentProcessing.Api.Models;
using DocumentProcessing.Api.Options;
using DocumentProcessing.Api.Services;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using DocumentProcessing.Storage.Options;
using Microsoft.Extensions.Options;
using Xunit;

namespace DocumentProcessing.Api.Tests;

public sealed class DocumentConversionServiceTests
{
    [Fact]
    public async Task ConvertToPdfAsync_uses_orchestrator_and_returns_generated_pdf()
    {
        string workspace = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string uploadRoot = Path.Combine(workspace, "uploads");
        string artifactRoot = Path.Combine(workspace, "artifacts");
        byte[] expectedPdf = "%PDF-1.7\n%%EOF"u8.ToArray();
        StubOrchestrator orchestrator = new(uploadRoot, artifactRoot, expectedPdf);
        DocumentConversionService service = CreateService(uploadRoot, artifactRoot, orchestrator);

        try
        {
            await using MemoryStream source = new("Merhaba"u8.ToArray());

            ConversionDownload result = await service.ConvertToPdfAsync(
                source,
                "rapor.txt",
                source.Length,
                CancellationToken.None);

            Assert.Equal("rapor.pdf", result.DownloadFileName);
            Assert.Equal(expectedPdf, await File.ReadAllBytesAsync(result.OutputPath));
            Assert.Equal("stub", result.Execution.Provider);
            Assert.NotEqual(Guid.Empty, result.JobId);
            Assert.False(File.Exists(orchestrator.SourcePath));

            service.CleanupOutput(result.JobId);
            Assert.False(Directory.Exists(Path.Combine(workspace, "artifacts", result.JobId.ToString("N"))));
        }
        finally
        {
            if (Directory.Exists(workspace))
            {
                Directory.Delete(workspace, recursive: true);
            }
        }
    }

    [Fact]
    public async Task ConvertToPdfAsync_rejects_unsupported_extensions_before_orchestration()
    {
        string workspace = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string uploadRoot = Path.Combine(workspace, "uploads");
        string artifactRoot = Path.Combine(workspace, "artifacts");
        StubOrchestrator orchestrator = new(uploadRoot, artifactRoot, "%PDF-1.7\n%%EOF"u8.ToArray());
        DocumentConversionService service = CreateService(uploadRoot, artifactRoot, orchestrator);

        try
        {
            await using MemoryStream source = new("test"u8.ToArray());

            await Assert.ThrowsAsync<NotSupportedException>(() =>
                service.ConvertToPdfAsync(source, "tehlikeli.exe", source.Length, CancellationToken.None));

            Assert.Null(orchestrator.SourcePath);
        }
        finally
        {
            if (Directory.Exists(workspace))
            {
                Directory.Delete(workspace, recursive: true);
            }
        }
    }

    private static DocumentConversionService CreateService(
        string uploadRoot,
        string artifactRoot,
        IConversionOrchestrator orchestrator)
    {
        ConversionApiOptions apiOptions = new()
        {
            MaxUploadBytes = 25 * 1024 * 1024,
            UploadAlias = "upload"
        };
        FileStorageOptions storageOptions = new()
        {
            ArtifactRoot = artifactRoot,
            Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["upload"] = uploadRoot
            }
        };

        return new DocumentConversionService(
            orchestrator,
            Microsoft.Extensions.Options.Options.Create(apiOptions),
            Microsoft.Extensions.Options.Options.Create(storageOptions));
    }

    private sealed class StubOrchestrator(
        string uploadRoot,
        string artifactRoot,
        byte[] pdf) : IConversionOrchestrator
    {
        public string? SourcePath { get; private set; }

        public async Task<ConversionExecutionResult> ExecuteAsync(
            ConversionRequest request,
            CancellationToken cancellationToken)
        {
            SourcePath = Path.Combine(uploadRoot, request.JobId.ToString("N"), request.SourceFileName);
            Assert.True(File.Exists(SourcePath));
            Assert.Equal("rapor.txt", request.SourceFileName);

            string outputDirectory = Path.Combine(
                artifactRoot,
                request.JobId.ToString("N"));
            Directory.CreateDirectory(outputDirectory);
            await File.WriteAllBytesAsync(
                Path.Combine(outputDirectory, "display.pdf"),
                pdf,
                cancellationToken);

            return ConversionExecutionResult.Success(
                $"artifact:///{request.JobId:N}/display.pdf",
                pdf.Length,
                new string('0', 64),
                "stub",
                1);
        }
    }
}
