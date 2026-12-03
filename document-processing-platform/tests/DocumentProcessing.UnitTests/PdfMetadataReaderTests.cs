using DocumentProcessing.Conversion.DependencyInjection;
using DocumentProcessing.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using Xunit;

namespace DocumentProcessing.UnitTests;

public sealed class PdfMetadataReaderTests
{
    [Fact]
    public void ReadPages_returns_numbered_rotated_media_box_dimensions_and_preserves_source()
    {
        using MemoryStream source = CreatePdf();
        source.Position = 7;
        using ServiceProvider services = new ServiceCollection().AddDocumentConversion().BuildServiceProvider();
        IPdfMetadataReader reader = services.GetRequiredService<IPdfMetadataReader>();

        var pages = reader.ReadPages(source);

        Assert.Collection(pages,
            page => Assert.Equal((1, 200, 300, 0), (page.Number, page.Width, page.Height, page.Rotation)),
            page => Assert.Equal((2, 500, 400, 90), (page.Number, page.Width, page.Height, page.Rotation)),
            page => Assert.Equal((3, 700, 600, 270), (page.Number, page.Width, page.Height, page.Rotation)));
        Assert.True(source.CanRead);
        Assert.Equal(7, source.Position);
    }

    [Fact]
    public void ReadPages_honors_cancellation_before_reading_source()
    {
        using MemoryStream source = new([1, 2, 3]);
        source.Position = 1;
        using ServiceProvider services = new ServiceCollection().AddDocumentConversion().BuildServiceProvider();
        IPdfMetadataReader reader = services.GetRequiredService<IPdfMetadataReader>();
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => { reader.ReadPages(source, cancellation.Token); });

        Assert.True(source.CanRead);
        Assert.Equal(1, source.Position);
    }

    [Fact]
    public void ReadPages_preserves_source_when_pdf_is_invalid()
    {
        using MemoryStream source = new([1, 2, 3]);
        source.Position = 1;
        using ServiceProvider services = new ServiceCollection().AddDocumentConversion().BuildServiceProvider();
        IPdfMetadataReader reader = services.GetRequiredService<IPdfMetadataReader>();

        Assert.ThrowsAny<Exception>(() => { reader.ReadPages(source); });

        Assert.True(source.CanRead);
        Assert.Equal(1, source.Position);
    }

    private static MemoryStream CreatePdf()
    {
        using PdfDocument document = new();
        AddPage(200, 300, 0);
        AddPage(400, 500, 450);
        AddPage(600, 700, -90);
        MemoryStream source = new();
        document.Save(source, closeStream: false);
        source.Position = 0;
        return source;

        void AddPage(int width, int height, int rotation)
        {
            PdfPage page = document.AddPage();
            page.Width = XUnit.FromPoint(width);
            page.Height = XUnit.FromPoint(height);
            page.Rotate = rotation;
        }
    }
}
