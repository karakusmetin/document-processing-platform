using DocumentProcessing.Conversion.Validation;
using PdfSharp.Pdf;
using Xunit;

namespace DocumentProcessing.UnitTests;

public sealed class PdfOutputValidationTests
{
    [Fact]
    public async Task ValidPdfWithShortStreamReadsIsAcceptedWithoutChangingBytes()
    {
        using PdfDocument document = new(); document.AddPage();
        using MemoryStream buffer = new(); document.Save(buffer, false);
        byte[] source = buffer.ToArray();
        using ShortReadStream output = new(source);
        await new PdfConversionOutputValidator().ValidateAsync(output, CancellationToken.None);
        Assert.Equal(0, output.Position);
        Assert.Equal(source, output.ToArray());
    }

    private sealed class ShortReadStream(byte[] content) : MemoryStream(content)
    {
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            base.ReadAsync(buffer, offset, Math.Min(count, 1), cancellationToken);
    }
}
