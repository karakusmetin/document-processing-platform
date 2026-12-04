using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Text;
using DocumentProcessing.Conversion.Options;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Errors;
using DocumentProcessing.Core.Models;
using Microsoft.Extensions.Options;

namespace DocumentProcessing.Conversion.Providers;

/// <summary>Unwraps signed content and delegates rendering; it does not validate signature trust.</summary>
public sealed class CmsConversionProvider(
    IFileFormatDetector detector,
    ConverterProviderAdapter converters,
    PdfPassThroughProvider pdf,
    IOptions<CmsConversionOptions> options) : IConversionProvider, IConverterInputLimit
{
    private readonly CmsConversionOptions _options = options.Value;
    /// <inheritdoc />
    public string Name => "cms-content";
    /// <inheritdoc />
    public long MaxInputBytes => _options.MaxInputBytes;
    /// <inheritdoc />
    public string InputLimitErrorCode => ConversionErrorCodes.ContainerLimitExceeded;
    /// <inheritdoc />
    public bool CanHandle(FileFormat sourceFormat, string profile) => sourceFormat == FileFormat.Cms;

    /// <inheritdoc />
    public async Task<ConversionProviderResult> ConvertAsync(Stream source, FileFormat sourceFormat, string profile, CancellationToken cancellationToken)
    {
        if (!CanHandle(sourceFormat, profile))
            throw new ConverterOperationException(ConversionErrorCodes.UnsupportedFormat, "CMS provider requires signed content.");
        byte[] payload = await new BoundedContentReader().ReadAsync(source, this, cancellationToken).ConfigureAwait(false);
        for (int depth = 0; depth < _options.MaxNestingDepth; depth++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SignedCms signed = new();
            try { signed.Decode(payload); }
            catch (CryptographicException ex)
            {
                throw new ConverterOperationException(ConversionErrorCodes.SourceFileCorrupted, "Signed content is not a readable CMS message.", ex);
            }
            payload = signed.ContentInfo.Content;
            if (payload.Length == 0)
                throw new ConverterOperationException(ConversionErrorCodes.SignedContentMissing, "The signature contains no document; the original content is required.");
            if (signed.SignerInfos.Count == 0)
                throw new ConverterOperationException(ConversionErrorCodes.SourceFileCorrupted, "Signed content has no signer.");
            if (payload.LongLength > MaxInputBytes)
                throw new ConverterOperationException(InputLimitErrorCode, "Embedded content exceeds the container limit.");
            using MemoryStream content = new(payload, writable: false);
            FileFormat format = await detector.DetectAsync(content, string.Empty, cancellationToken).ConfigureAwait(false);
            if (format == FileFormat.Cms)
                continue;
            if (format == FileFormat.Unknown)
                format = await DetectEmbeddedAsync(content, payload, cancellationToken).ConfigureAwait(false);
            content.Position = 0;
            ConversionProviderResult result;
            if (format == FileFormat.Pdf)
                result = await pdf.ConvertAsync(content, format, profile, cancellationToken).ConfigureAwait(false);
            else if (format != FileFormat.Unknown && converters.CanHandle(format, profile))
                result = await converters.ConvertAsync(content, format, profile, cancellationToken).ConfigureAwait(false);
            else
                throw new ConverterOperationException(ConversionErrorCodes.EmbeddedFormatUnsupported, "The embedded format cannot be safely identified or has no registered converter.");
            return new ConversionProviderResult(result.Content, Name + "/" + result.ProviderName);
        }
        throw new ConverterOperationException(ConversionErrorCodes.ContainerLimitExceeded, "Signed container nesting exceeds the configured limit.");
    }

    private async Task<FileFormat> DetectEmbeddedAsync(MemoryStream content, byte[] bytes, CancellationToken cancellationToken)
    {
        // A common OLE signature cannot distinguish DOC/XLS/PPT. Do not guess a family.
        foreach (FileFormat candidate in FileFormat.ConvertibleFormats.Values
            .Where(format => format.Name is not ("doc" or "xls" or "ppt" or "txt" or "csv")))
        {
            content.Position = 0;
            FileFormat detected = await detector.DetectAsync(content, "embedded" + candidate.DefaultExtension, cancellationToken).ConfigureAwait(false);
            if (detected != FileFormat.Unknown) return detected;
        }
        Encoding? encoding = null;
        int offset = 0;
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        { encoding = new UTF8Encoding(false, true); offset = 3; }
        else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        { encoding = new UnicodeEncoding(false, false, true); offset = 2; }
        else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        { encoding = new UnicodeEncoding(true, false, true); offset = 2; }
        if (encoding is not null)
        {
            try
            {
                string text = encoding.GetString(bytes, offset, bytes.Length - offset);
                if (!text.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')))
                    return FileFormat.Text;
            }
            catch (DecoderFallbackException) { return FileFormat.Unknown; }
        }
        return FileFormat.Unknown;
    }
}
