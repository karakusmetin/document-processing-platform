using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using PdfSharp.Pdf.IO;

namespace DocumentProcessing.Conversion.Metadata;

public sealed class PdfMetadataReader : IPdfMetadataReader
{
    public IReadOnlyList<PdfPageInfo> ReadPages(Stream source, CancellationToken cancellationToken = default)
    {
        if (source is null) throw new ArgumentNullException(nameof(source));
        cancellationToken.ThrowIfCancellationRequested();
        if (!source.CanRead || !source.CanSeek)
            throw new ArgumentException("The PDF stream must be readable and seekable.", nameof(source));

        long originalPosition = source.Position;
        try
        {
            source.Position = 0;
            using var document = PdfReader.Open(source, PdfDocumentOpenMode.Import);
            cancellationToken.ThrowIfCancellationRequested();
            if (document.PageCount == 0)
                throw new InvalidDataException("The PDF has no pages.");

            var pages = new PdfPageInfo[document.PageCount];
            for (int index = 0; index < pages.Length; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var page = document.Pages[index];
                int rotation = (page.Rotate % 360 + 360) % 360;
                bool rotated = rotation is 90 or 270;
                pages[index] = new PdfPageInfo(
                    index + 1,
                    Convert.ToInt32(rotated ? page.MediaBox.Height : page.MediaBox.Width),
                    Convert.ToInt32(rotated ? page.MediaBox.Width : page.MediaBox.Height),
                    rotation);
            }
            return pages;
        }
        finally
        {
            source.Position = originalPosition;
        }
    }
}
