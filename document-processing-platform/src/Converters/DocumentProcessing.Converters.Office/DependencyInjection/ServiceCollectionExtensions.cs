using DocumentProcessing.Converters.Office.Options;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Infrastructure.ProcessExecution.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using DocumentProcessing.Infrastructure.ProcessExecution;
#if NETSTANDARD2_0
using System.Runtime.InteropServices;
#endif

namespace DocumentProcessing.Converters.Office.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOfficeConversion(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<LibreOfficeOptions>()
            .Bind(configuration.GetSection(LibreOfficeOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.RuntimeRelativePath), "RuntimeRelativePath is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ExecutableRelativePath), "ExecutableRelativePath is required")
            .Validate(o => !IsPathFullyQualified(o.ExecutableRelativePath), "ExecutableRelativePath must be relative to RuntimeRelativePath")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ProfileTemplateRelativePath), "ProfileTemplateRelativePath is required")
            .Validate(o => !IsPathFullyQualified(o.ProfileTemplateRelativePath), "ProfileTemplateRelativePath must be relative to RuntimeRelativePath")
            .Validate(o => o.TimeoutSeconds > 0, "TimeoutSeconds must be positive")
            .Validate(o => !o.UsePersistentProcess || IsWindows(), "Persistent LibreOffice mode requires the Windows bundle")
            .Validate(o => !o.UsePersistentProcess || o.StartupTimeoutSeconds > 0, "StartupTimeoutSeconds must be positive")
            .ValidateOnStart();

        services.AddProcessExecution();
        services.AddSingleton<LibreOfficeSession>();
        services.AddHostedService(sp => sp.GetRequiredService<LibreOfficeSession>());
        services.AddSingleton<IConverterProvider>(sp => new OfficeConverter(
            sp.GetRequiredService<IOptions<LibreOfficeOptions>>(),
            sp.GetRequiredService<IExternalProcessRunner>(),
            sp.GetRequiredService<LibreOfficeSession>()));
        return services;
    }

    private static bool IsWindows()
    {
#if NETSTANDARD2_0
        return RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
#else
        return OperatingSystem.IsWindows();
#endif
    }

    private static bool IsPathFullyQualified(string path)
    {
#if NETSTANDARD2_0
        if (!Path.IsPathRooted(path))
            return false;
        if (!IsWindows())
            return true;
        return path.Length > 1 && ((path[0] == '\\' || path[0] == '/') && (path[1] == '\\' || path[1] == '/')
            || path.Length > 2 && ((path[0] >= 'A' && path[0] <= 'Z') || (path[0] >= 'a' && path[0] <= 'z'))
                && path[1] == ':' && (path[2] == '\\' || path[2] == '/'));
#else
        return Path.IsPathFullyQualified(path);
#endif
    }
}
