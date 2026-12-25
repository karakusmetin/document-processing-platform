namespace DocumentProcessing.Conversion.Options;

/// <summary>Bounds CMS/P7S decoding without fetching detached documents.</summary>
public sealed class CmsConversionOptions
{
    /// <summary>Configuration section for signed-content display copies.</summary>
    public const string SectionName = "CmsConversion";
    /// <summary>Maximum compressed container size before buffering or decoding.</summary>
    public long MaxInputBytes { get; set; } = 64 * 1024 * 1024;
    /// <summary>Maximum number of signed envelopes that can be unwrapped.</summary>
    public int MaxNestingDepth { get; set; } = 4;
}
