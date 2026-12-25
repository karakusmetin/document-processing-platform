using DocumentProcessing.Conversion.Detection;
using Xunit;

namespace DocumentProcessing.UnitTests;

public sealed class ImageFormatDetectionTests
{
    [Theory]
    [InlineData("quadrants.jpg", "source.jpeg", "jpeg")]
    [InlineData("quadrants.png", "source.PNG", "png")]
    [InlineData("quadrants.bmp", "source.bmp", "bmp")]
    [InlineData("pages-raw.tif", "source.tiff", "tiff")]
    [InlineData("quadrants.png", "source.jpg", "unknown")]
    [InlineData("quadrants.jpg", "source.png", "unknown")]
    [InlineData("deferred.gif", "source.gif", "gif")]
    [InlineData("quadrants.png", "source.gif", "unknown")]
    public async Task Detect_ValidatesImageFamilyAndPreservesStreamPosition(string fixture, string name, string expected)
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", fixture));
        using MemoryStream stream = new([0, 0, ..bytes]);
        stream.Position = 2;
        var format = await new BasicFileFormatDetector().DetectAsync(stream, name, CancellationToken.None);
        Assert.Equal(expected, format.Name);
        Assert.Equal(2, stream.Position);
    }
}
