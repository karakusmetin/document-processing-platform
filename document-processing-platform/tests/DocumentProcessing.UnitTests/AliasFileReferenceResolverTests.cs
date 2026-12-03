using DocumentProcessing.Storage.Options;
using DocumentProcessing.Storage.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace DocumentProcessing.UnitTests;

public sealed class AliasFileReferenceResolverTests
{
    [Fact]
    public async Task OpenReadAsync_WhenTraversalTargetsSiblingWithRootPrefix_RejectsReference()
    {
        string directory = Path.Combine(Path.GetTempPath(), "document-storage-tests-" + Guid.NewGuid().ToString("N"));
        string root = Path.Combine(directory, "root");
        string sibling = Path.Combine(directory, "root-sibling");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(sibling);
        await File.WriteAllTextAsync(Path.Combine(sibling, "secret.txt"), "outside storage");

        try
        {
            AliasFileReferenceResolver resolver = CreateResolver(root);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            {
                using Stream stream = await resolver.OpenReadAsync(
                    "source://documents/%2e%2e%2froot-sibling/secret.txt", CancellationToken.None);
            });
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpenReadAsync_WhenFileIsInsideRoot_OpensWithOrWithoutTrailingSeparator(bool trailingSeparator)
    {
        string root = Path.Combine(Path.GetTempPath(), "document-storage-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "nested"));
        await File.WriteAllTextAsync(Path.Combine(root, "nested", "sample.txt"), "inside storage");

        try
        {
            AliasFileReferenceResolver resolver = CreateResolver(
                trailingSeparator ? root + Path.DirectorySeparatorChar : root);
            using Stream stream = await resolver.OpenReadAsync("source://documents/nested/sample.txt", CancellationToken.None);
            using StreamReader reader = new(stream);

            Assert.Equal("inside storage", await reader.ReadToEndAsync());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static AliasFileReferenceResolver CreateResolver(string root) => new(Options.Create(new FileStorageOptions
    {
        ArtifactRoot = root,
        Aliases = new Dictionary<string, string> { ["source"] = root }
    }));
}