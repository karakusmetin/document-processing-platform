namespace DocumentProcessing.Api.Options;

public sealed class ConversionApiOptions
{
    public const string SectionName = "ConversionApi";
    public const long DefaultMaxUploadBytes = 25 * 1024 * 1024;

    public long MaxUploadBytes { get; init; } = DefaultMaxUploadBytes;
    public string UploadAlias { get; init; } = "upload";
    public string Profile { get; init; } = "display-copy";
    public string StorageRoot { get; init; } = "App_Data";
}
