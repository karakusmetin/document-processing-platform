using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using DocumentProcessing.Contracts.Converter;
using DocumentProcessing.Conversion.DependencyInjection;
using DocumentProcessing.Converters.Image.DependencyInjection;
using DocumentProcessing.Converters.Text.DependencyInjection;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace DocumentProcessing.UnitTests;

public sealed class CmsConversionTests : IDisposable
{
    private readonly RSA _key = RSA.Create(2048);
    private readonly X509Certificate2 _certificate;

    public CmsConversionTests()
    {
        CertificateRequest request = new("CN=Synthetic conversion test", _key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        _certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }

    [Theory]
    [InlineData("source.p7s")]
    [InlineData("source.pdf")]
    public async Task AttachedPdf_IsUnwrappedWithoutChangingPdfBytes(string fileName)
    {
        byte[] pdf = Pdf();
        var (result, content) = await Run(Sign(pdf), fileName);
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(pdf, content);
        Assert.StartsWith("cms-content/", result.Provider);
    }

    [Fact]
    public async Task AttachedPng_UsesRegisteredImageEngine()
    {
        byte[] png = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", "quadrants.png"));
        var (result, content) = await Run(Sign(png));
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal("cms-content/Image Converter", result.Provider);
        using MemoryStream stream = new(content!);
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.Single(pdf.Pages);
    }

    [Theory]
    [InlineData("utf8")]
    [InlineData("utf16")]
    [InlineData("utf16be")]
    public async Task AttachedUnicodeText_UsesTextEngine(string encodingName)
    {
        Encoding encoding = encodingName switch { "utf16" => new UnicodeEncoding(false, true, true), "utf16be" => new UnicodeEncoding(true, true, true), _ => new UTF8Encoding(true, true) };
        byte[] text = [..encoding.GetPreamble(), ..encoding.GetBytes("Türkçe belge içeriği")];
        var (result, content) = await Run(Sign(text));
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal("cms-content/Text Converter", result.Provider);
        Assert.Equal("%PDF-"u8.ToArray(), content!.Take(5).ToArray());
    }

    [Fact]
    public async Task AttachedOpenXml_UsesOfficeFamilyWithoutGuessingLegacyOle()
    {
        using MemoryStream content = new();
        using (ZipArchive zip = new(content, ZipArchiveMode.Create, true))
        {
            using (StreamWriter document = new(zip.CreateEntry("word/document.xml").Open())) document.Write("<document/>");
            using StreamWriter types = new(zip.CreateEntry("[Content_Types].xml").Open());
            types.Write("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/></Types>");
        }
        Office office = new(Pdf());
        var (result, _) = await Run(Sign(content.ToArray()), office: office);
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(DocumentType.Docx, office.SourceType);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DetachedOrEmptyContent_RequiresOriginalWithoutWritingOutput(bool detached)
    {
        byte[] message = detached ? Sign(Pdf(), true) : Convert.FromHexString("302706092A864886F70D010702A01A30180201013100300F06092A864886F70D010701A00204003100");
        var (result, content) = await Run(message);
        Assert.False(result.IsSuccess);
        Assert.Equal("SIGNED_CONTENT_MISSING", result.ErrorCode);
        Assert.False(result.Retryable);
        Assert.Null(content);
    }

    [Fact]
    public async Task CorruptCms_IsRejectedWithoutWritingOutput()
    {
        var (result, content) = await Run("not CMS"u8.ToArray());
        Assert.False(result.IsSuccess);
        Assert.Equal("SOURCE_FILE_CORRUPTED", result.ErrorCode);
        Assert.Null(content);
    }

    [Fact]
    public async Task UnknownEmbeddedContent_IsNotGuessedAsOfficeOrText()
    {
        foreach (byte[] payload in new[] { new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }, new byte[] { 0, 1, 2, 3 } })
        {
            var (result, content) = await Run(Sign(payload));
            Assert.False(result.IsSuccess);
            Assert.Equal("EMBEDDED_FORMAT_UNSUPPORTED", result.ErrorCode);
            Assert.Null(content);
        }
    }

    [Fact]
    public async Task NestedCms_DelegatesWithinLimitAndRejectsExcessiveDepth()
    {
        byte[] pdf = Pdf();
        var (allowed, output) = await Run(Sign(Sign(pdf)));
        Assert.True(allowed.IsSuccess, allowed.ErrorMessage);
        Assert.Equal(pdf, output);
        byte[] nested = pdf;
        for (int i = 0; i < 5; i++) nested = Sign(nested);
        var (rejected, partial) = await Run(nested);
        Assert.Equal("CONTAINER_LIMIT_EXCEEDED", rejected.ErrorCode);
        Assert.Null(partial);
    }

    [Fact]
    public async Task ContainerSizeAndDepthSettingsAreApplied()
    {
        var (size, _) = await Run(Sign(Pdf()), settings: new() { ["CmsConversion:MaxInputBytes"] = "10" });
        Assert.Equal("CONTAINER_LIMIT_EXCEEDED", size.ErrorCode);
        var (depth, _) = await Run(Sign(Sign(Pdf())), settings: new() { ["CmsConversion:MaxNestingDepth"] = "1" });
        Assert.Equal("CONTAINER_LIMIT_EXCEEDED", depth.ErrorCode);
    }

    [Fact]
    public async Task CancellationIsNotConvertedIntoFailure()
    {
        using CancellationTokenSource cancellation = new(); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Run(Sign(Pdf()), cancellationToken: cancellation.Token));
    }

    [Fact]
    public async Task PdfLookingCorruptPayloadIsRejectedBeforeStorage()
    {
        var (result, content) = await Run(Sign("%PDF-not a real PDF"u8.ToArray()));
        Assert.False(result.IsSuccess);
        Assert.Equal("CONVERSION_OUTPUT_INVALID", result.ErrorCode);
        Assert.Null(content);
    }

    private async Task<(ConversionExecutionResult, byte[]?)> Run(byte[] bytes, string name = "source.p7s", Office? office = null,
        Dictionary<string, string?>? settings = null, CancellationToken cancellationToken = default)
    {
        ServiceCollection services = new();
        Store store = new();
        services.AddSingleton<IDocumentSource>(new Source(bytes));
        services.AddSingleton<IArtifactStore>(store);
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings ?? new()).Build();
        services.AddImageConversion(configuration);
        services.AddTextConversion(configuration);
        if (office is not null) services.AddSingleton<IConverterProvider>(office);
        services.AddDocumentConversion(configuration);
        using ServiceProvider provider = services.BuildServiceProvider();
        var result = await provider.GetRequiredService<IConversionOrchestrator>().ExecuteAsync(new ConversionRequest
        {
            JobId = Guid.NewGuid(), CorrelationId = "cms-test", SourceFileName = name,
            SourceReference = "local:///source", Profile = "display-copy", Attempt = 1
        }, cancellationToken);
        return (result, store.Content);
    }

    private byte[] Sign(byte[] content, bool detached = false)
    {
        SignedCms cms = new(new ContentInfo(content), detached);
        cms.ComputeSignature(new CmsSigner(_certificate));
        return cms.Encode();
    }

    private byte[] Pdf()
    {
        using PdfDocument document = new(); document.AddPage();
        using MemoryStream output = new(); document.Save(output, false); return output.ToArray();
    }

    public void Dispose() { _certificate.Dispose(); _key.Dispose(); }

    private sealed class Source(byte[] content) : IDocumentSource
    {
        public Task<Stream> OpenReadAsync(string reference, CancellationToken cancellationToken) => Task.FromResult<Stream>(new MemoryStream(content));
    }

    private sealed class Store : IArtifactStore
    {
        public byte[]? Content { get; private set; }
        public Task<bool> ExistsAsync(Guid id, string name, CancellationToken token) => Task.FromResult(false);
        public async Task<ArtifactWriteResult> SaveAsync(Guid id, string name, Stream content, CancellationToken token)
        {
            using MemoryStream output = new(); await content.CopyToAsync(output, token);
            Content = output.ToArray(); return new("artifact:///cms.pdf", Content.Length, "test-hash");
        }
    }

    private sealed class Office(byte[] pdf) : IConverterProvider
    {
        public string Name => "test-office";
        public DocumentType? SourceType { get; private set; }
        public bool CanConvert(DocumentType source, DocumentType target) => source == DocumentType.Docx && target == DocumentType.Pdf;
        public Task<ConverterResult> ConvertAsync(ConverterRequest request, CancellationToken token = default)
        {
            SourceType = request.SourceType;
            return Task.FromResult(new ConverterResult { IsSuccessful = true, Content = pdf, DocumentType = DocumentType.Pdf });
        }
    }
}
