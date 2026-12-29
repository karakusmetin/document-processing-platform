using DocumentProcessing.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace DocumentProcessing.Converters.Html.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddHtmlConversion(this IServiceCollection services) =>
        services.AddSingleton<IConverterProvider, HtmlConverter>();
}
