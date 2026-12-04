using DocumentProcessing.Conversion.Detection;
using DocumentProcessing.Conversion.Errors;
using DocumentProcessing.Conversion.Metadata;
using DocumentProcessing.Conversion.Options;
using DocumentProcessing.Conversion.Providers;
using DocumentProcessing.Conversion.Services;
using DocumentProcessing.Conversion.Validation;
using DocumentProcessing.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace DocumentProcessing.Conversion.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers display-copy conversion with host CMS resource settings.</summary>
    public static IServiceCollection AddDocumentConversion(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CmsConversionOptions>(configuration.GetSection(CmsConversionOptions.SectionName));
        return services.AddDocumentConversion();
    }

    public static IServiceCollection AddDocumentConversion(this IServiceCollection services)
    {
        services.AddLogging();
        services.AddOptions<CmsConversionOptions>()
            .Validate(o => o.MaxInputBytes > 0 && o.MaxInputBytes <= int.MaxValue, "CMS byte limit must be between 1 and 2147483647.")
            .Validate(o => o.MaxNestingDepth > 0 && o.MaxNestingDepth <= 16, "CMS nesting limit must be between 1 and 16.")
            .ValidateOnStart();
        services.AddSingleton<IFileFormatDetector, BasicFileFormatDetector>();
        services.AddSingleton<IPdfMetadataReader, PdfMetadataReader>();
        services.AddSingleton<PdfPassThroughProvider>();
        services.AddSingleton<IConversionProvider>(sp => sp.GetRequiredService<PdfPassThroughProvider>());
        services.AddSingleton<ConverterProviderAdapter>();
        services.AddSingleton<IConversionProvider>(sp => sp.GetRequiredService<ConverterProviderAdapter>());
        services.AddSingleton<IConversionProvider, CmsConversionProvider>();
        services.AddSingleton<IConversionRequestValidator, ConversionRequestValidator>();
        services.AddSingleton<IConversionProviderResolver, ConversionProviderResolver>();
        services.AddSingleton<IConversionOutputValidator, PdfConversionOutputValidator>();
        services.AddSingleton<IConversionErrorMessageProvider, ResourceConversionErrorMessageProvider>();
        services.AddSingleton<IConversionFailureMapper, ConversionFailureMapper>();
        services.AddSingleton<IConversionOrchestrator, ConversionOrchestrator>();
        return services;
    }
}
