namespace DocumentProcessing.Converters.Image.Options;

/// <summary>Resource limits for raster-to-PDF conversion. Images are never resized to meet a limit.</summary>
public sealed class ImageConversionOptions
{
    /// <summary>Configuration section containing image conversion settings.</summary>
    public const string SectionName = "ImageConversion";
    /// <summary>Maximum compressed source size in bytes.</summary>
    public long MaxInputBytes { get; set; } = 64 * 1024 * 1024;
    /// <summary>Maximum number of TIFF pages.</summary>
    public int MaxPages { get; set; } = 200;
    /// <summary>Maximum decoded pixel count on a single page.</summary>
    public long MaxPixelsPerPage { get; set; } = 25_000_000;
    /// <summary>Maximum sum of pixel counts over all pages.</summary>
    public long MaxTotalPixels { get; set; } = 200_000_000;
    /// <summary>Resolution used when a decoder supplies no valid physical resolution.</summary>
    public double DefaultDpi { get; set; } = 72;
    /// <summary>Maximum PDF page side length in points.</summary>
    public double MaxPageDimensionPoints { get; set; } = 14_400;
}
