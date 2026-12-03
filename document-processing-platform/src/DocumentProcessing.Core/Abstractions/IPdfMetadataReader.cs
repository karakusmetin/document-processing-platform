using DocumentProcessing.Core.Models;

namespace DocumentProcessing.Core.Abstractions;

public interface IPdfMetadataReader
{
    /// <summary>Reads all PDF pages from a readable, seekable stream.</summary>
    /// <remarks>The stream remains open and its original position is restored, including on failure.</remarks>
    IReadOnlyList<PdfPageInfo> ReadPages(Stream source, CancellationToken cancellationToken = default);
}
