using DocumentProcessing.Converters.Html.DependencyInjection;
using DocumentProcessing.Storage.DependencyInjection;
using DocumentProcessing.Conversion.DependencyInjection;
using DocumentProcessing.Converters.Office.DependencyInjection;
using DocumentProcessing.Converters.Text.DependencyInjection;
using DocumentProcessing.Converters.Image.DependencyInjection;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

if (args.Length is not (2 or 3))
{
    Console.Error.WriteLine("Usage: Sample.NuGet <input-directory> <output-directory> [libreoffice-runtime-directory]");
    return 1;
}

string input = Path.GetFullPath(args[0]);
string output = Path.GetFullPath(args[1]);
string runtime = args.Length == 3
    ? Path.GetFullPath(args[2])
    : Path.Combine(AppContext.BaseDirectory, "runtimes", "libreoffice", "win-x64");
HostApplicationBuilder builder = Host.CreateApplicationBuilder();
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["FileStorage:Aliases:local"] = input,
    ["FileStorage:ArtifactRoot"] = output,
    ["LibreOffice:RuntimeRelativePath"] = runtime,
    ["LibreOffice:ExecutableRelativePath"] = "program/soffice.com",
    ["LibreOffice:UsePersistentProcess"] = "true",
    ["LibreOffice:TimeoutSeconds"] = "180",
    ["LibreOffice:StartupTimeoutSeconds"] = "90",
    ["LibreOffice:WorkspaceRoot"] = Path.Combine(output, "office")
});
builder.Services.AddFileStorage(builder.Configuration);
builder.Services.AddOfficeConversion(builder.Configuration);
builder.Services.AddTextConversion(builder.Configuration);
builder.Services.AddImageConversion(builder.Configuration);
builder.Services.AddHtmlConversion();
builder.Services.AddDocumentConversion(builder.Configuration);

using IHost host = builder.Build();
await host.StartAsync();
int failures = 0;
try
{
    IConversionOrchestrator converter = host.Services.GetRequiredService<IConversionOrchestrator>();
    foreach (string path in Directory.EnumerateFiles(input))
    {
        string name = Path.GetFileName(path);
        var request = new ConversionRequest
        {
            JobId = Guid.NewGuid(),
            CorrelationId = name,
            SourceFileName = name,
            SourceReference = "local:///" + Uri.EscapeDataString(name),
            Profile = "display-copy",
            Attempt = 1
        };
        ConversionExecutionResult result = await converter.ExecuteAsync(request, CancellationToken.None);
        if (!result.IsSuccess)
        {
            failures++;
            Console.Error.WriteLine(name + " " + result.ErrorCode + " " + result.ErrorMessage);
        }
        else
        {
            Console.WriteLine(name + " -> " + result.OutputReference + " " + result.OutputSize + " B");
        }
    }
}
finally
{
    await host.StopAsync();
}

return failures == 0 ? 0 : 1;
