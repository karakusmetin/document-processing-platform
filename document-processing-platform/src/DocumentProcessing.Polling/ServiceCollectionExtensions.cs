using DocumentProcessing.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DocumentProcessing.Polling;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPollingConversion(this IServiceCollection services, TimeSpan pollInterval)
    {
        if (services is null)
            throw new ArgumentNullException(nameof(services));

        if (pollInterval < TimeSpan.FromMilliseconds(1) || pollInterval > TimeSpan.FromMilliseconds(int.MaxValue))
            throw new ArgumentOutOfRangeException(nameof(pollInterval));

        services.AddHostedService(provider => new PollingConversionService(
            provider.GetRequiredService<IConversionJobStore>(),
            provider.GetRequiredService<IConversionOrchestrator>(),
            pollInterval,
            provider.GetRequiredService<ILogger<PollingConversionService>>()));

        return services;
    }
}
