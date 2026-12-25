using DocumentProcessing.Api.Models;
using DocumentProcessing.Api.Options;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using DocumentProcessing.Storage.Options;
using Microsoft.Extensions.Options;

namespace DocumentProcessing.Api.Services;

public sealed class DocumentConversionService
{
    private const string OutputArtifactName = "display.pdf";

    private static readonly HashSet<string> SupportedExtensions = FileFormat.ConvertibleFormats.Values
        .Select(format => format.DefaultExtension)
        .Append(FileFormat.Cms.DefaultExtension)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private readonly IConversionOrchestrator _orchestrator;
    private readonly ConversionApiOptions _apiOptions;
    private readonly FileStorageOptions _storageOptions;

    public DocumentConversionService(
        IConversionOrchestrator orchestrator,
        IOptions<ConversionApiOptions> apiOptions,
        IOptions<FileStorageOptions> storageOptions)
    {
        _orchestrator = orchestrator;
        _apiOptions = apiOptions.Value;
        _storageOptions = storageOptions.Value;
    }

    public long MaxUploadBytes => _apiOptions.MaxUploadBytes;

    public bool Supports(string fileName) =>
        SupportedExtensions.Contains(Path.GetExtension(fileName));

    public async Task<ConversionDownload> ConvertToPdfAsync(
        Stream source,
        string originalFileName,
        long declaredLength,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);

        string safeFileName = Path.GetFileName(originalFileName);
        if (string.IsNullOrWhiteSpace(safeFileName))
            throw new ArgumentException("A file name is required.", nameof(originalFileName));
        if (!Supports(safeFileName))
            throw new NotSupportedException("The uploaded file type is not supported.");
        if (declaredLength <= 0 || declaredLength > MaxUploadBytes)
            throw new InvalidDataException("The uploaded file size is outside the allowed range.");

        Guid jobId = Guid.NewGuid();
        string uploadRoot = GetUploadRoot();
        string uploadJobRoot = Path.Combine(uploadRoot, jobId.ToString("N"));
        string artifactJobRoot = Path.Combine(_storageOptions.ArtifactRoot, jobId.ToString("N"));
        string sourcePath = Path.Combine(uploadJobRoot, safeFileName);
        bool succeeded = false;

        try
        {
            Directory.CreateDirectory(uploadJobRoot);
            await SaveBoundedAsync(source, sourcePath, cancellationToken);

            ConversionRequest request = new()
            {
                JobId = jobId,
                CorrelationId = jobId.ToString("N"),
                SourceFileName = safeFileName,
                SourceReference = BuildSourceReference(jobId, safeFileName),
                Profile = _apiOptions.Profile,
                Attempt = 1
            };

            ConversionExecutionResult execution = await _orchestrator.ExecuteAsync(request, cancellationToken);
            if (!execution.IsSuccess)
                return new ConversionDownload(jobId, string.Empty, string.Empty, execution);

            string outputPath = Path.Combine(artifactJobRoot, OutputArtifactName);
            if (!File.Exists(outputPath))
                throw new FileNotFoundException("The conversion artifact was not created.", outputPath);

            succeeded = true;
            return new ConversionDownload(
                jobId,
                outputPath,
                Path.GetFileNameWithoutExtension(safeFileName) + ".pdf",
                execution);
        }
        finally
        {
            TryDeleteDirectory(uploadJobRoot);
            if (!succeeded)
                TryDeleteDirectory(artifactJobRoot);
        }
    }

    public void CleanupOutput(Guid jobId) =>
        TryDeleteDirectory(Path.Combine(_storageOptions.ArtifactRoot, jobId.ToString("N")));

    private string GetUploadRoot()
    {
        if (!_storageOptions.Aliases.TryGetValue(_apiOptions.UploadAlias, out string? root) ||
            string.IsNullOrWhiteSpace(root))
        {
            throw new InvalidOperationException($"Storage alias '{_apiOptions.UploadAlias}' is not configured.");
        }

        return Path.GetFullPath(root);
    }

    private string BuildSourceReference(Guid jobId, string fileName) =>
        $"{_apiOptions.UploadAlias}:///{jobId:N}/{Uri.EscapeDataString(fileName)}";

    private async Task SaveBoundedAsync(Stream source, string destination, CancellationToken cancellationToken)
    {
        await using FileStream output = new(
            destination,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        byte[] buffer = new byte[64 * 1024];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            total += read;
            if (total > MaxUploadBytes)
                throw new InvalidDataException("The uploaded file exceeds the allowed size.");
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        await output.FlushAsync(cancellationToken);
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
