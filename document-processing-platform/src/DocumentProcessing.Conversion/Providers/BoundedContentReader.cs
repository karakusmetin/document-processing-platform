using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Errors;

namespace DocumentProcessing.Conversion.Providers;

internal sealed class BoundedContentReader
{
    public async Task<byte[]> ReadAsync(Stream source, IConverterInputLimit? limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (limit is not null && source.CanSeek && source.Length - source.Position > limit.MaxInputBytes)
            throw new ConverterOperationException(limit.InputLimitErrorCode, "Source exceeds the converter input size limit.");
        using MemoryStream content = new();
        if (limit is null)
            await source.CopyToAsync(content, 81920, cancellationToken).ConfigureAwait(false);
        else
        {
            byte[] buffer = new byte[81920];
            while (true)
            {
                long remaining = limit.MaxInputBytes - content.Length;
                int count = remaining >= buffer.Length ? buffer.Length : (int)remaining + 1;
                int read = await source.ReadAsync(buffer, 0, count, cancellationToken).ConfigureAwait(false);
                if (read == 0) break;
                if (read > remaining)
                    throw new ConverterOperationException(limit.InputLimitErrorCode, "Source exceeds the converter input size limit.");
                await content.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
            }
        }
        cancellationToken.ThrowIfCancellationRequested();
        return content.ToArray();
    }
}
