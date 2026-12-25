using DocumentProcessing.Conversion.DependencyInjection;
using DocumentProcessing.Converters.Image.DependencyInjection;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PdfSharp.Pdf.IO;
using Xunit;

namespace DocumentProcessing.UnitTests;

public sealed class ImagePipelineTests
{
    [Theory]
    [InlineData("quadrants.jpg", 1)]
    [InlineData("quadrants.png", 1)]
    [InlineData("quadrants.bmp", 1)]
    [InlineData("pages-tiff_lzw.tif", 3)]
    [InlineData("animated.gif", 1)]
    public async Task Orchestrator_DetectsConvertsAndStoresRealImagePdf(string name, int pages)
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", name));
        ServiceCollection services = new();
        Store store = new();
        services.AddSingleton<IDocumentSource>(new Source(bytes));
        services.AddSingleton<IArtifactStore>(store);
        services.AddImageConversion(new ConfigurationBuilder().Build());
        services.AddDocumentConversion();
        using ServiceProvider provider = services.BuildServiceProvider();
        var result = await provider.GetRequiredService<IConversionOrchestrator>().ExecuteAsync(new ConversionRequest
        {
            JobId = Guid.NewGuid(), CorrelationId = "image-test", SourceReference = "local:///" + name,
            SourceFileName = name, Profile = "display-copy", Attempt = 1
        }, CancellationToken.None);
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal("Image Converter", result.Provider);
        Assert.NotNull(store.Content);
        using MemoryStream output = new(store.Content);
        using var pdf = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        Assert.Equal(pages, pdf.PageCount);
    }

    private sealed class Source(byte[] content) : IDocumentSource
    {
        public Task<Stream> OpenReadAsync(string reference, CancellationToken cancellationToken) =>
            Task.FromResult<Stream>(new MemoryStream(content, writable: false));
    }

    private sealed class Store : IArtifactStore
    {
        public byte[]? Content { get; private set; }
        public Task<bool> ExistsAsync(Guid id, string name, CancellationToken cancellationToken) => Task.FromResult(false);
        public async Task<ArtifactWriteResult> SaveAsync(Guid id, string name, Stream content, CancellationToken cancellationToken)
        {
            using MemoryStream output = new();
            await content.CopyToAsync(output, cancellationToken);
            Content = output.ToArray();
            return new("artifact:///image.pdf", Content.Length, "test-hash");
        }
    }
}
