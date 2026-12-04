using DocumentProcessing.Contracts.Converter;
using DocumentProcessing.Converters.Image;
using DocumentProcessing.Converters.Image.Options;
using DocumentProcessing.Converters.Image.DependencyInjection;
using DocumentProcessing.Core.Errors;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PdfSharp.Pdf.IO;
using Xunit;

namespace DocumentProcessing.UnitTests.Converters.Image;

public sealed class ImageConverterTests
{
    [Fact]
    public async Task Convert_SuccessMustContainPdfInsteadOfOriginalImageBytes()
    {
        byte[] png = Fixture("quadrants.png");
        ConverterResult result = await Create().ConvertAsync(new ConverterRequest
        {
            Content = png,
            SourceType = DocumentType.Png,
            TargetType = DocumentType.Pdf
        });

        Assert.True(result.IsSuccessful, result.ErrorMessage);
        Assert.Equal("%PDF-"u8.ToArray(), result.Content!.Take(5).ToArray());
    }

    [Theory]
    [InlineData("quadrants.jpg", DocumentType.Jpg, 1)]
    [InlineData("quadrants.jpg", DocumentType.Jpeg, 1)]
    [InlineData("quadrants.png", DocumentType.Png, 1)]
    [InlineData("alpha.png", DocumentType.Png, 1)]
    [InlineData("quadrants.bmp", DocumentType.Bmp, 1)]
    [InlineData("pages-raw.tif", DocumentType.Tif, 3)]
    [InlineData("pages-tiff_lzw.tif", DocumentType.Tiff, 3)]
    [InlineData("pages-tiff_adobe_deflate.tif", DocumentType.Tiff, 3)]
    [InlineData("fax.tif", DocumentType.Tif, 1)]
    public async Task Convert_ProducesExpectedPagesAndPhysicalSize(string fixture, DocumentType type, int pages)
    {
        byte[] source = Fixture(fixture);
        byte[] original = source.ToArray();
        ConverterResult result = await Convert(source, type);
        Assert.True(result.IsSuccessful, result.ErrorMessage);
        using MemoryStream stream = new(result.Content!);
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.Equal(pages, pdf.PageCount);
        foreach (var page in pdf.Pages)
        {
            Assert.InRange(page.Width.Point, 71.9, 72.1);
            Assert.InRange(page.Height.Point, 35.9, 36.1);
        }
        Assert.Equal(original, source);
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)]
    [InlineData(5)] [InlineData(6)] [InlineData(7)] [InlineData(8)]
    public async Task Convert_ExifOrientationPreservesPhysicalDimensions(int orientation)
    {
        ConverterResult result = await Convert(Fixture($"orientation-{orientation}.jpg"), DocumentType.Jpg);
        Assert.True(result.IsSuccessful, result.ErrorMessage);
        using MemoryStream stream = new(result.Content!);
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.InRange(pdf.Pages[0].Width.Point, orientation >= 5 ? 35.9 : 71.9, orientation >= 5 ? 36.1 : 72.1);
        Assert.InRange(pdf.Pages[0].Height.Point, orientation >= 5 ? 71.9 : 35.9, orientation >= 5 ? 72.1 : 36.1);
    }

    [Theory]
    [InlineData("quadrants.png", DocumentType.Jpg)]
    [InlineData("quadrants.jpg", DocumentType.Tif)]
    [InlineData("deferred.gif", DocumentType.Png)]
    public async Task Convert_MismatchedContentIsRejected(string fixture, DocumentType type)
    {
        ConverterResult result = await Convert(Fixture(fixture), type);
        Assert.False(result.IsSuccessful);
        Assert.Equal(ConversionErrorCodes.SourceFileCorrupted, result.ErrorCode);
        Assert.Null(result.Content);
    }

    [Fact]
    public async Task Convert_CorruptOrEmptyInputIsRejected()
    {
        foreach (byte[] source in new[] { Array.Empty<byte>(), "not an image"u8.ToArray(), Fixture("quadrants.png")[..40] })
        {
            ConverterResult result = await Convert(source, DocumentType.Png);
            Assert.False(result.IsSuccessful);
            Assert.Equal(ConversionErrorCodes.SourceFileCorrupted, result.ErrorCode);
        }
    }

    [Fact]
    public async Task Convert_ResourceLimitsFailWithoutReturningPartialPdf()
    {
        ImageConversionOptions[] limits =
        [
            new() { MaxInputBytes = 10 }, new() { MaxPixelsPerPage = 100 },
            new() { MaxPages = 2 }, new() { MaxTotalPixels = 10_000 },
            new() { MaxPageDimensionPoints = 10 }
        ];
        foreach (ImageConversionOptions limit in limits)
        {
            ConverterResult result = await Create(limit).ConvertAsync(Request(Fixture("pages-raw.tif"), DocumentType.Tif));
            Assert.False(result.IsSuccessful);
            Assert.Equal(ConversionErrorCodes.ImageLimitExceeded, result.ErrorCode);
            Assert.Null(result.Content);
        }
    }

    [Fact]
    public async Task Convert_CancellationIsPropagated()
    {
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().ConvertAsync(
            Request(Fixture("quadrants.png"), DocumentType.Png), cancellation.Token));
    }

    [Fact]
    public async Task Convert_TiffWithBrokenNextDirectoryMustNotReturnPartialPdf()
    {
        byte[] source = Fixture("pages-raw.tif");
        int directory = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(source.AsSpan(4, 4));
        int entries = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(source.AsSpan(directory, 2));
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(source.AsSpan(directory + 2 + entries * 12, 4), source.Length + 100);
        ConverterResult result = await Convert(source, DocumentType.Tif);
        Assert.False(result.IsSuccessful);
        Assert.Equal(ConversionErrorCodes.SourceFileCorrupted, result.ErrorCode);
        Assert.Null(result.Content);
    }

    [Fact]
    public async Task Convert_TiffMissingResolutionUsesFallbackWithoutUnitConversion()
    {
        ConverterResult result = await Convert(Fixture("missing-resolution-cm.tif"), DocumentType.Tif);
        Assert.True(result.IsSuccessful, result.ErrorMessage);
        using MemoryStream output = new(result.Content!);
        using var pdf = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        Assert.Equal(120, pdf.Pages[0].Width.Point, precision: 2);
        Assert.Equal(60, pdf.Pages[0].Height.Point, precision: 2);
    }

    [Theory]
    [InlineData(DocumentType.Webp)] [InlineData(DocumentType.Docx)]
    public void CanConvert_UnsupportedFormatsStayDisabled(DocumentType type)
    {
        Assert.False(Create().CanConvert(type, DocumentType.Pdf));
        Assert.False(Create().CanConvert(DocumentType.Png, DocumentType.Docx));
    }

    [Theory]
    [InlineData("deferred.gif")]
    [InlineData("animated.gif")]
    [InlineData("transparent.gif")]
    public async Task Convert_GifUsesFirstFrameAsOneDisplayPage(string fixture)
    {
        Assert.True(Create().CanConvert(DocumentType.Gif, DocumentType.Pdf));
        ConverterResult result = await Convert(Fixture(fixture), DocumentType.Gif);
        Assert.True(result.IsSuccessful, result.ErrorMessage);
        using MemoryStream output = new(result.Content!);
        using var pdf = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        Assert.Single(pdf.Pages);
        Assert.Equal(120, pdf.Pages[0].Width.Point, 2);
        Assert.Equal(60, pdf.Pages[0].Height.Point, 2);
    }

    [Fact]
    public void Registration_RejectsInvalidConfiguration()
    {
        ServiceCollection services = new();
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ImageConversion:MaxPages"] = "0" }).Build();
        services.AddImageConversion(config);
        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<ImageConversionOptions>>().Value);
    }

    private ImageConverter Create(ImageConversionOptions? options = null) => new(Options.Create(options ?? new()));
    private byte[] Fixture(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", name));
    private ConverterRequest Request(byte[] content, DocumentType type) => new() { Content = content, SourceType = type, TargetType = DocumentType.Pdf };
    private Task<ConverterResult> Convert(byte[] content, DocumentType type) => Create().ConvertAsync(Request(content, type));
}
