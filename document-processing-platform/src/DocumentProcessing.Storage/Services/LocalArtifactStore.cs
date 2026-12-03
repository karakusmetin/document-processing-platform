using System.Security.Cryptography;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using DocumentProcessing.Storage.Options;
using Microsoft.Extensions.Options;

namespace DocumentProcessing.Storage.Services;

public sealed class LocalArtifactStore(IOptions<FileStorageOptions> options) : IArtifactStore
{
    private readonly FileStorageOptions _options = options.Value;

    public Task<bool> ExistsAsync(Guid jobId, string fileName, CancellationToken cancellationToken)
    {
        string path = BuildPath(jobId, fileName);
        return Task.FromResult(File.Exists(path));
    }

    public async Task<ArtifactWriteResult> SaveAsync(
        Guid jobId,
        string fileName,
        Stream content,
        CancellationToken cancellationToken)
    {
        string path = BuildPath(jobId, fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        string tempPath = path + ".tmp";
#if NETSTANDARD2_0
        using FileStream output = new(
#else
        await using FileStream output = new(
#endif
            tempPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = new byte[64 * 1024];
        long size = 0;
        int read;
        while ((read = await content.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
        {
            await output.WriteAsync(buffer, 0, read, cancellationToken);
            hash.AppendData(buffer, 0, read);
            size += read;
        }

        await output.FlushAsync(cancellationToken);
        output.Close();
#if NETSTANDARD2_0
        if (File.Exists(path))
            File.Replace(tempPath, path, destinationBackupFileName: null);
        else
            File.Move(tempPath, path);
#else
        File.Move(tempPath, path, overwrite: true);
#endif

#if NETSTANDARD2_0
        string relative = $"{jobId:N}/{Path.GetFileName(path)}";
        string sha256 = BitConverter.ToString(hash.GetHashAndReset()).Replace("-", string.Empty).ToLowerInvariant();
#else
        string relative = Path.GetRelativePath(_options.ArtifactRoot, path).Replace('\\', '/');
        string sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
#endif
        return new ArtifactWriteResult(
            $"artifact://{relative}",
            size,
            sha256);
    }

    private string BuildPath(Guid jobId, string fileName)
    {
        string safeName = Path.GetFileName(fileName);
        return Path.Combine(_options.ArtifactRoot, jobId.ToString("N"), safeName);
    }
}
