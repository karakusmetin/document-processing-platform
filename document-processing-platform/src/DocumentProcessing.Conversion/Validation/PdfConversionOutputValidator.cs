using DocumentProcessing.Core.Errors;
using PdfSharp.Pdf.IO;

namespace DocumentProcessing.Conversion.Validation;

public sealed class PdfConversionOutputValidator : IConversionOutputValidator
{
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    public async Task ValidateAsync(Stream output, CancellationToken cancellationToken)
    {
        if (output is null) throw new ArgumentNullException(nameof(output));

        if (!output.CanRead || !output.CanSeek || output.Length < PdfSignature.Length)
        {
            throw InvalidOutput();
        }

        output.Position = 0;
        byte[] signature = new byte[PdfSignature.Length];
        int bytesRead = 0;
        while (bytesRead < signature.Length)
        {
            int count = await output.ReadAsync(signature, bytesRead, signature.Length - bytesRead, cancellationToken).ConfigureAwait(false);
            if (count == 0) break;
            bytesRead += count;
        }
        output.Position = 0;

        if (bytesRead != PdfSignature.Length || !signature.AsSpan().SequenceEqual(PdfSignature))
        {
            throw InvalidOutput();
        }
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var document = PdfReader.Open(output, PdfDocumentOpenMode.Import);
            if (document.PageCount == 0) throw InvalidOutput();
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (Exception ex) when (ex is PdfReaderException or InvalidOperationException or ArgumentException or InvalidDataException)
        {
            throw new ConverterOperationException(ConversionErrorCodes.ConversionOutputInvalid, "The PDF cannot be parsed as a paged document.", ex);
        }
        finally { output.Position = 0; }
    }

    private static ConverterOperationException InvalidOutput() =>
        new(
            ConversionErrorCodes.ConversionOutputInvalid,
            "PDF signature validation failed.");
}
