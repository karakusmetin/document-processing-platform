using DocumentProcessing.Contracts.Converter;

using DocumentProcessing.Converters.Image.Options;
using DocumentProcessing.Converters.Image.Rendering;
using DocumentProcessing.Core.Errors;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using DocumentProcessing.Core.Providers;
using Microsoft.Extensions.Options;

namespace DocumentProcessing.Converters.Image;

/// <summary>Produces PDF display copies from supported raster image files.</summary>
public sealed class ImageConverter(IOptions<ImageConversionOptions> options) : ConverterProviderBase, IConverterInputLimit
{
    private readonly ImageConversionOptions _options = options.Value;

    /// <inheritdoc />
    public override string Name => "Image Converter";

    /// <inheritdoc />
    public long MaxInputBytes => _options.MaxInputBytes;

    /// <inheritdoc />
    public string InputLimitErrorCode => ConversionErrorCodes.ImageLimitExceeded;

    /// <inheritdoc />
    public override bool CanConvert(DocumentType sourceType, DocumentType targetType) =>
        targetType == DocumentType.Pdf && FileFormat.ImageFormats.ContainsKey(sourceType);

    /// <inheritdoc />
    protected override Task<byte[]> ConvertCoreAsync(ConverterRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Content.Length > _options.MaxInputBytes)
            throw new ConverterOperationException(ConversionErrorCodes.ImageLimitExceeded, "Image input exceeds the configured size limit.");
        ImageFrameReader reader = new(_options);
        ImagePdfWriter writer = new(_options);
        return Task.FromResult(writer.Write(reader.Read(request.Content, request.SourceType, cancellationToken), cancellationToken));
    }
}
