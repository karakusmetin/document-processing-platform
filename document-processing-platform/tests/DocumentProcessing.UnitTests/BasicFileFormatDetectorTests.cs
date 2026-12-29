using System.Text;
using System.IO.Compression;
using DocumentProcessing.Conversion.Detection;
using DocumentProcessing.Core.Models;
using Xunit;

namespace DocumentProcessing.UnitTests;

public sealed class BasicFileFormatDetectorTests
{
    [Fact]
    public async Task DetectAsync_WhenPdfHeaderExists_ReturnsPdf()
    {
        BasicFileFormatDetector detector = new();
        await using MemoryStream stream = new(Encoding.ASCII.GetBytes("%PDF-1.7\n"));

        FileFormat result = await detector.DetectAsync(stream, "sample.bin", CancellationToken.None);

        Assert.Equal(FileFormat.Pdf, result);
        Assert.Equal(0, stream.Position);
    }

    [Theory]
    [InlineData("sample.doc", "word/document.xml", "wordprocessingml.document", "docx")]
    [InlineData("sample.xls", "xl/workbook.xml", "spreadsheetml.sheet", "xlsx")]
    [InlineData("sample.ppt", "ppt/presentation.xml", "presentationml.presentation", "pptx")]
    public async Task DetectAsync_LegacyExtensionWithValidatedOpenXml_ReturnsActualFamilyFormat(
        string name, string part, string family, string expected)
    {
        using MemoryStream stream = new();
        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using (StreamWriter document = new(archive.CreateEntry(part).Open()))
                document.Write("<document/>");
            using StreamWriter types = new(archive.CreateEntry("[Content_Types].xml").Open());
            types.Write($"<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Override PartName=\"/{part}\" ContentType=\"application/vnd.openxmlformats-officedocument.{family}.main+xml\"/></Types>");
        }
        stream.Position = 0;

        FileFormat result = await new BasicFileFormatDetector().DetectAsync(stream, name, CancellationToken.None);

        Assert.Equal(expected, result.Name);
        Assert.Equal(0, stream.Position);
    }

    [Theory]
    [InlineData("<!DOCTYPE html><html><body>sample</body></html>")]
    [InlineData("\uFEFF  <P class='title'>İçerik</P>")]
    public async Task DetectAsync_HtmlDocumentOrFragment(string content)
    {
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(content));
        Assert.Equal(FileFormat.Html, await new BasicFileFormatDetector().DetectAsync(stream, "page.html", CancellationToken.None));
        Assert.Equal(0, stream.Position);
    }

    [Theory]
    [InlineData("ordinary text")]
    [InlineData("<!DOCTYPE svg><svg/>")]
    [InlineData("<htmlish>not html</htmlish>")]
    public async Task DetectAsync_RejectsInvalidHtml(string content)
    {
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(content));

        FileFormat result = await new BasicFileFormatDetector().DetectAsync(stream, "page.html", CancellationToken.None);

        Assert.Equal(FileFormat.Unknown, result);
        Assert.Equal(0, stream.Position);
    }
}
