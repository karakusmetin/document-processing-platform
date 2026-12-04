using DocumentProcessing.Converters.Image.Options;
using DocumentProcessing.Core.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DocumentProcessing.Converters.Image.DependencyInjection;

/// <summary>Registers the packaged raster image conversion engine.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds JPEG, PNG, BMP, GIF and TIFF conversion without an external application.</summary>
    public static IServiceCollection AddImageConversion(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ImageConversionOptions>()
            .Bind(configuration.GetSection(ImageConversionOptions.SectionName))
            .Validate(o => o.MaxInputBytes > 0 && o.MaxPages > 0 && o.MaxPages <= short.MaxValue,
                "Image size and page limits must be positive; MaxPages cannot exceed 32767.")
            .Validate(o => o.MaxPixelsPerPage > 0 && o.MaxPixelsPerPage <= int.MaxValue / 4 && o.MaxTotalPixels >= o.MaxPixelsPerPage,
                "Image pixel limits are invalid.")
            .Validate(o => o.DefaultDpi > 0 && !double.IsInfinity(o.DefaultDpi) && o.MaxPageDimensionPoints > 0 && o.MaxPageDimensionPoints <= 14_400,
                "Image DPI and PDF page dimensions are invalid.")
            .ValidateOnStart();
        services.AddSingleton<IConverterProvider, ImageConverter>();
        return services;
    }
}
