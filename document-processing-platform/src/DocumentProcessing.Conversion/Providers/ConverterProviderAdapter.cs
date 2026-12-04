using DocumentProcessing.Contracts.Converter;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Errors;
using DocumentProcessing.Core.Models;

namespace DocumentProcessing.Conversion.Providers;

public sealed class ConverterProviderAdapter(
    IEnumerable<IConverterProvider> converters) : IConversionProvider
{
    private readonly IReadOnlyList<IConverterProvider> _converters = converters.ToArray();

    public string Name => "converter-provider-adapter";

    public bool CanHandle(FileFormat sourceFormat, string profile) =>
        TryGetDocumentType(sourceFormat, out DocumentType sourceType) &&
        _converters.Any(converter => converter.CanConvert(sourceType, DocumentType.Pdf));

    public async Task<ConversionProviderResult> ConvertAsync(
        Stream source,
        FileFormat sourceFormat,
        string profile,
        CancellationToken cancellationToken)
    {
        if (!TryGetDocumentType(sourceFormat, out DocumentType sourceType))
        {
            throw new ConverterOperationException(
                ConversionErrorCodes.UnsupportedFormat,
                $"No converter mapping exists for format '{sourceFormat.Name}'.");
        }

        IConverterProvider? converter = _converters.FirstOrDefault(
            candidate => candidate.CanConvert(sourceType, DocumentType.Pdf));

        if (converter is null)
        {
            throw new ConverterOperationException(
                ConversionErrorCodes.ProviderUnavailable,
                $"No converter provider is available for '{sourceFormat.Name}'.");
        }

        using MemoryStream input = new();
        if (converter is IConverterInputLimit limit)
        {
            if (source.CanSeek && source.Length - source.Position > limit.MaxInputBytes)
                throw new ConverterOperationException(limit.InputLimitErrorCode, "Source exceeds the converter input size limit.");
            byte[] buffer = new byte[81920];
            while (true)
            {
                long remaining = limit.MaxInputBytes - input.Length;
                int count = remaining >= buffer.Length ? buffer.Length : (int)remaining + 1;
                int read = await source.ReadAsync(buffer, 0, count, cancellationToken).ConfigureAwait(false);
                if (read == 0) break;
                if (read > remaining)
                    throw new ConverterOperationException(limit.InputLimitErrorCode, "Source exceeds the converter input size limit.");
                await input.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
            }
        }
        else
            await source.CopyToAsync(input, 81920, cancellationToken).ConfigureAwait(false);
        if (input.Length == 0)
        {
            throw new ConverterOperationException(
                ConversionErrorCodes.SourceFileCorrupted,
                "Source document is empty.");
        }

        ConverterResult result = await converter.ConvertAsync(
            new ConverterRequest
            {
                Content = input.ToArray(),
                SourceType = sourceType,
                TargetType = DocumentType.Pdf
            },
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        if (!result.IsSuccessful)
        {
            throw new ConverterOperationException(
                result.ErrorCode ?? ConversionErrorCodes.Unexpected,
                result.ErrorMessage ?? "Converter provider failed.");
        }

        if (result.DocumentType != DocumentType.Pdf || result.Content is null)
        {
            throw new ConverterOperationException(
                ConversionErrorCodes.ConversionOutputInvalid,
                "Converter provider returned an invalid result contract.");
        }

        return new ConversionProviderResult(
            new MemoryStream(result.Content, writable: false),
            converter.Name);
    }

    private static bool TryGetDocumentType(FileFormat format, out DocumentType documentType)
    {
        foreach (KeyValuePair<DocumentType, FileFormat> entry in FileFormat.ConvertibleFormats)
        {
            if (entry.Value == format)
            {
                documentType = entry.Key;
                return true;
            }
        }

        documentType = default;
        return false;
    }
}
