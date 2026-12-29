using System.Text;
using DocumentProcessing.Contracts.Converter;
using DocumentProcessing.Core.Errors;
using DocumentProcessing.Core.Providers;
using Microsoft.Playwright;

namespace DocumentProcessing.Converters.Html;

public sealed class HtmlConverter : ConverterProviderBase
{
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    public override string Name => "HTML Converter";

    public override bool CanConvert(DocumentType sourceType, DocumentType targetType) =>
        sourceType == DocumentType.Html && targetType == DocumentType.Pdf;

    protected override async Task<byte[]> ConvertCoreAsync(ConverterRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string executable = Path.Combine(AppContext.BaseDirectory, "runtimes", "chromium", "win-x64", "chrome-headless-shell.exe");
        if (!File.Exists(executable))
            throw new ConverterOperationException(ConversionErrorCodes.RuntimeNotFound, "Bundled Chromium runtime is missing.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            string html = Utf8.GetString(request.Content).TrimStart('\uFEFF');
            using var playwright = await Playwright.CreateAsync().ConfigureAwait(false);
            using var registration = timeout.Token.Register(playwright.Dispose);
            await using var browser = await playwright.Chromium.LaunchAsync(new()
            {
                ExecutablePath = executable,
                ChromiumSandbox = true,
                Headless = true
            }).ConfigureAwait(false);
            var page = await browser.NewPageAsync(new()
            {
                JavaScriptEnabled = false,
                Offline = true,
                ServiceWorkers = ServiceWorkerPolicy.Block
            }).ConfigureAwait(false);
            // Fulfil a synthetic document so the content policy applies before any input is parsed.
            const string origin = "https://document.invalid/";
            await page.Context.RouteAsync("**/*", route =>
                route.Request.Url == origin && route.Request.IsNavigationRequest && route.Request.Frame == page.MainFrame
                    ? route.FulfillAsync(new()
                    {
                        ContentType = "text/html; charset=utf-8",
                        Body = html,
                        Headers = new Dictionary<string, string>
                        {
                            ["Content-Security-Policy"] = "default-src 'none'; img-src data:; style-src 'unsafe-inline'; font-src data:; base-uri 'none'; form-action 'none'"
                        }
                    })
                    : route.AbortAsync()).ConfigureAwait(false);
            await page.GotoAsync(origin).ConfigureAwait(false);
            return await page.PdfAsync(new() { Format = "A4", PrintBackground = true, PreferCSSPageSize = true }).ConfigureAwait(false);
        }
        catch (DecoderFallbackException ex)
        {
            throw new ConverterOperationException(ConversionErrorCodes.SourceFileCorrupted, "HTML must be UTF-8.", ex);
        }
        catch (Exception ex) when (timeout.IsCancellationRequested || ex is TimeoutException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new ConverterOperationException(ConversionErrorCodes.ConversionTimeout, "HTML rendering timed out.", ex);
        }
        catch (PlaywrightException ex)
        {
            throw new ConverterOperationException(ConversionErrorCodes.EngineCrashed, "Chromium rendering failed.", ex);
        }
    }
}
