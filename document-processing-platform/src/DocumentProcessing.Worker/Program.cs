using DocumentProcessing.Conversion.DependencyInjection;
using DocumentProcessing.Converters.Office.DependencyInjection;
using DocumentProcessing.Converters.Text.DependencyInjection;
using DocumentProcessing.Converters.Html.DependencyInjection;
using DocumentProcessing.Converters.Image.DependencyInjection;
using DocumentProcessing.Storage.DependencyInjection;
using DocumentProcessing.Worker.DependencyInjection;
using DocumentProcessing.Worker.LocalConversion;
using Microsoft.Extensions.Configuration.Json;
using Queue.Messaging.RabbitMq.DependencyInjection;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

if (OperatingSystem.IsLinux())
{
    int baseSettings = builder.Configuration.Sources
        .ToList()
        .FindIndex(source => source is JsonConfigurationSource { Path: "appsettings.json" });

    builder.Configuration.Sources.Insert(baseSettings + 1, new JsonConfigurationSource
    {
        Path = "appsettings.Linux.json",
        Optional = false,
        ReloadOnChange = false
    });
}

string? mode = builder.Configuration["Worker:Mode"];
string? localWorkspace = null;
if (mode == "Local")
{
    string? configuredWorkspace = builder.Configuration["LocalConversion:WorkspaceRoot"];
    if (string.IsNullOrWhiteSpace(configuredWorkspace) || !Path.IsPathFullyQualified(configuredWorkspace))
        throw new InvalidOperationException("LocalConversion:WorkspaceRoot must be an absolute path in Local mode.");

    localWorkspace = Path.GetFullPath(configuredWorkspace);
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["FileStorage:Aliases:local"] = Path.Combine(localWorkspace, "input"),
        ["FileStorage:ArtifactRoot"] = Path.Combine(localWorkspace, "output"),
        ["LibreOffice:WorkspaceRoot"] = Path.Combine(localWorkspace, "office")
    });
    builder.Logging.ClearProviders().AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
}
else
{
    builder.Services.AddWindowsService(options => options.ServiceName = "DocumentProcessingWorker");
}

builder.Services.AddFileStorage(builder.Configuration);
builder.Services.AddOfficeConversion(builder.Configuration);
builder.Services.AddTextConversion(builder.Configuration);
builder.Services.AddHtmlConversion();
builder.Services.AddImageConversion(builder.Configuration);
builder.Services.AddDocumentConversion(builder.Configuration);

switch (mode)
{
    case "Local":
        builder.Services.AddSingleton<LocalConversionWorker>();
        break;
    case "RabbitMq":
    case null:
        builder.Services.AddRabbitMqMessaging(builder.Configuration).AddRabbitMqTopologyInitialization();
        builder.Services.AddConversionMessaging(builder.Configuration);
        break;
    default:
        throw new InvalidOperationException("Worker:Mode must be RabbitMq or Local.");
}

using IHost host = builder.Build();
if (localWorkspace is null)
{
    await host.RunAsync();
}
else
{
    await host.StartAsync();
    CancellationToken stopping = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
    try
    {
        await host.Services.GetRequiredService<LocalConversionWorker>().RunAsync(localWorkspace, stopping);
    }
    catch (OperationCanceledException) when (stopping.IsCancellationRequested)
    {
    }
    finally
    {
        await host.StopAsync();
    }
}
