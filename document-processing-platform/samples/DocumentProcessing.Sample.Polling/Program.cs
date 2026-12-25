using DocumentProcessing.Conversion.DependencyInjection;
using DocumentProcessing.Converters.Office.DependencyInjection;
using DocumentProcessing.Converters.Text.DependencyInjection;
using DocumentProcessing.Converters.Image.DependencyInjection;
using DocumentProcessing.Core.Models;
using DocumentProcessing.Polling;
using DocumentProcessing.Sample.Polling;
using DocumentProcessing.Storage.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

if (args.Length != 3)
{
    Console.Error.WriteLine("Usage: DocumentProcessing.Sample.Polling <input-directory> <output-directory> <libreoffice-runtime-directory>");
    return 1;
}

string inputDirectory = Path.GetFullPath(args[0]);
if (!Directory.Exists(inputDirectory))
{
    Console.Error.WriteLine($"Input directory was not found: {inputDirectory}");
    return 1;
}

string[] inputFileNames = Directory.EnumerateFiles(inputDirectory)
    .Select(path => Path.GetFileName(path))
    .ToArray();
if (inputFileNames.Length == 0)
{
    Console.Error.WriteLine("The input directory contains no files.");
    return 1;
}

HostApplicationBuilder builder = Host.CreateApplicationBuilder();
builder.Configuration["FileStorage:Aliases:local"] = inputDirectory;
builder.Configuration["FileStorage:ArtifactRoot"] = Path.GetFullPath(args[1]);
builder.Configuration["LibreOffice:RuntimeRelativePath"] = Path.GetFullPath(args[2]);
builder.Configuration["LibreOffice:ExecutableRelativePath"] ??=
    OperatingSystem.IsWindows() ? "program/soffice.com" : "program/soffice";

builder.Services.AddFileStorage(builder.Configuration);
builder.Services.AddOfficeConversion(builder.Configuration);
builder.Services.AddTextConversion(builder.Configuration);
builder.Services.AddImageConversion(builder.Configuration);
builder.Services.AddDocumentConversion(builder.Configuration);
builder.Services.AddSingleton<IConversionJobStore>(services =>
    new LocalSampleJobStore(inputFileNames, services.GetRequiredService<IHostApplicationLifetime>()));
builder.Services.AddPollingConversion(TimeSpan.FromSeconds(2));

using IHost host = builder.Build();
LocalSampleJobStore jobStore = (LocalSampleJobStore)host.Services.GetRequiredService<IConversionJobStore>();
await host.RunAsync();
return jobStore.SuccessCount == inputFileNames.Length ? 0 : 1;
