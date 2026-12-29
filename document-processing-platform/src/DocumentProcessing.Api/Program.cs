using DocumentProcessing.Api.Endpoints;
using DocumentProcessing.Api.Options;
using DocumentProcessing.Api.Services;
using DocumentProcessing.Conversion.DependencyInjection;
using DocumentProcessing.Converters.Image.DependencyInjection;
using DocumentProcessing.Converters.Office.DependencyInjection;
using DocumentProcessing.Converters.Text.DependencyInjection;
using DocumentProcessing.Converters.Html.DependencyInjection;
using DocumentProcessing.Storage.DependencyInjection;
using Microsoft.AspNetCore.Http.Features;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

ConversionApiOptions apiOptions = builder.Configuration
    .GetSection(ConversionApiOptions.SectionName)
    .Get<ConversionApiOptions>() ?? new ConversionApiOptions();

string storageRoot = ResolvePath(builder.Environment.ContentRootPath, apiOptions.StorageRoot);
builder.Configuration[$"FileStorage:Aliases:{apiOptions.UploadAlias}"] = Path.Combine(storageRoot, "uploads");
builder.Configuration["FileStorage:ArtifactRoot"] = Path.Combine(storageRoot, "artifacts");
builder.Configuration["LibreOffice:WorkspaceRoot"] = Path.Combine(storageRoot, "office");

long requestLimit = apiOptions.MaxUploadBytes + 1024 * 1024;
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = requestLimit);
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = requestLimit);
builder.Services.AddOptions<ConversionApiOptions>()
    .Bind(builder.Configuration.GetSection(ConversionApiOptions.SectionName))
    .Validate(options => options.MaxUploadBytes > 0, "MaxUploadBytes must be positive.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.UploadAlias), "UploadAlias is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Profile), "Profile is required.")
    .ValidateOnStart();

builder.Services.AddProblemDetails();
builder.Services.AddFileStorage(builder.Configuration);
builder.Services.AddOfficeConversion(builder.Configuration);
builder.Services.AddTextConversion(builder.Configuration);
builder.Services.AddHtmlConversion();
builder.Services.AddImageConversion(builder.Configuration);
builder.Services.AddDocumentConversion(builder.Configuration);
builder.Services.AddSingleton<DocumentConversionService>();

WebApplication app = builder.Build();
app.UseExceptionHandler();

app.MapGet("/api/health", () => Results.Ok(new { status = "healthy" }));
app.MapConversionEndpoints();

app.Run();

static string ResolvePath(string contentRoot, string configuredPath) =>
    Path.GetFullPath(Path.IsPathFullyQualified(configuredPath)
        ? configuredPath
        : Path.Combine(contentRoot, configuredPath));

public partial class Program;
