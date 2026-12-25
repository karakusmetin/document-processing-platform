using System.IO.Compression;
#if NETSTANDARD2_0
using System.Runtime.InteropServices;
#endif
using DocumentProcessing.Contracts.Converter;
using DocumentProcessing.Converters.Office.Options;
using DocumentProcessing.Core.Errors;
using DocumentProcessing.Core.Models;
using DocumentProcessing.Core.Providers;
using DocumentProcessing.Infrastructure.ProcessExecution;
using Microsoft.Extensions.Options;

namespace DocumentProcessing.Converters.Office
{
    public sealed class OfficeConverter : ConverterProviderBase
    {
        private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

        internal static IReadOnlyList<string> HeadlessArguments { get; } =
            ["--headless", "--nologo", "--nodefault", "--norestore", "--nofirststartwizard"];

        private readonly LibreOfficeOptions _options;
        private readonly IExternalProcessRunner _processRunner;
        private readonly LibreOfficeSession? _session;

        public OfficeConverter(IOptions<LibreOfficeOptions> options, IExternalProcessRunner processRunner)
            : this(options, processRunner, null)
        {
        }

        internal OfficeConverter(
            IOptions<LibreOfficeOptions> options, IExternalProcessRunner processRunner, LibreOfficeSession? session)
        {
            _options = options.Value;
            _processRunner = processRunner;
            _session = _options.UsePersistentProcess ? session : null;
        }

        public override string Name => "Office Converter";

        public override bool CanConvert(DocumentType sourceType, DocumentType targetType)
        {
            bool supportedSource = FileFormat.OfficeFormats.ContainsKey(sourceType);

            return supportedSource && targetType == DocumentType.Pdf;
        }

        protected override async Task<byte[]> ConvertCoreAsync(ConverterRequest request, CancellationToken cancellationToken)
        {
            string workDir = Path.Combine(GetWorkspaceRoot(_options), Guid.NewGuid().ToString("N"));
            string inputDir = Path.Combine(workDir, "input");
            string outputDir = Path.Combine(workDir, "output");

            try
            {
                Directory.CreateDirectory(inputDir);
                Directory.CreateDirectory(outputDir);
                string extension = GetInputExtension(request.SourceType);
                string inputFile = Path.Combine(inputDir, $"document{extension}");
#if NETSTANDARD2_0
                using (FileStream input = new(inputFile, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                    await input.WriteAsync(request.Content, 0, request.Content.Length, cancellationToken);
#else
                await File.WriteAllBytesAsync(inputFile, request.Content, cancellationToken);
#endif
                string outputFile = Path.Combine(outputDir, "document.pdf");

                if (_session is null)
                {
                    (string sofficePath, string profileTemplatePath) = ResolveRuntime(_options);
                    string profileDir = Path.Combine(workDir, "profile");
                    ExtractProfileTemplate(profileTemplatePath, profileDir, cancellationToken);
                    await RunSofficeAsync(sofficePath, inputFile, outputDir, profileDir, request.SourceType, cancellationToken);
                }
                else
                {
                    await _session.ConvertAsync(inputFile, outputFile, GetExportFilter(request.SourceType), cancellationToken);
                }
                return await ReadAndValidateOutputAsync(outputFile, cancellationToken);
            }
            finally
            {
                TryDeleteDirectory(workDir);
            }
        }

        internal static string GetWorkspaceRoot(LibreOfficeOptions options) =>
            Path.GetFullPath(Path.Combine(options.WorkspaceRoot ?? Path.GetTempPath(), "docproc-office"));

        internal static (string Executable, string ProfileTemplate) ResolveRuntime(LibreOfficeOptions options)
        {
            string sofficePath = ResolveRuntimeFile(options, options.ExecutableRelativePath,
                "LibreOffice executable path runtime directory dışına çıkamaz.");
            if (!File.Exists(sofficePath))
            {
                throw new ConverterOperationException(
                    ConversionErrorCodes.RuntimeNotFound,
                    $"Bundled LibreOffice runtime bulunamadı: {sofficePath}");
            }

            string profileTemplatePath = ResolveRuntimeFile(options, options.ProfileTemplateRelativePath,
                "LibreOffice profile template path runtime directory dışına çıkamaz.");
            if (!File.Exists(profileTemplatePath))
            {
                throw new ConverterOperationException(
                    ConversionErrorCodes.RuntimeNotFound,
                    $"LibreOffice profil şablonu bulunamadı: {profileTemplatePath}");
            }

            return (sofficePath, profileTemplatePath);
        }

        private async Task RunSofficeAsync(string sofficePath, string inputFile, string outputDir, string profileDir, DocumentType sourceType, CancellationToken cancellationToken)
        {
            string profileUri = new Uri(profileDir).AbsoluteUri;

            ProcessRunRequest runRequest = new()
            {
                FileName = sofficePath,
                Arguments =
                [
                    .. HeadlessArguments,
                    $"-env:UserInstallation={profileUri}",
                    "--convert-to",
                    "pdf:" + GetExportFilter(sourceType),
                    "--outdir",
                    outputDir,
                    inputFile
                ],
                Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds)
            };

            ProcessRunResult result;
            try
            {
                result = await _processRunner.RunAsync(runRequest, cancellationToken);
            }
            catch (Exception ex) when (ex is not ConverterOperationException and not OperationCanceledException)
            {
                throw new ConverterOperationException(
                    ConversionErrorCodes.ProcessStartFailed,
                    $"LibreOffice process başlatılamadı: {ex.Message}",
                    ex);
            }

            if (result.TimedOut)
            {
                throw new ConverterOperationException(
                    ConversionErrorCodes.ConversionTimeout,
                    $"LibreOffice dönüşümü {_options.TimeoutSeconds} saniye içinde tamamlanmadı.");
            }

            if (result.ExitCode != 0)
            {
                string stdErr = result.StandardError;
                string truncatedError = stdErr.Length > 2000 ? stdErr.Substring(0, 2000) : stdErr;
                throw new ConverterOperationException(
                    ConversionErrorCodes.EngineCrashed,
                    $"LibreOffice çıkış kodu {result.ExitCode}: {truncatedError}");
            }
        }

        private static async Task<byte[]> ReadAndValidateOutputAsync(string outputFile, CancellationToken cancellationToken)
        {
            if (!File.Exists(outputFile))
            {
                throw new ConverterOperationException(
                    ConversionErrorCodes.OutputNotProduced,
                    "LibreOffice PDF çıktısı üretmedi.");
            }

#if NETSTANDARD2_0
            byte[] content;
            using (FileStream output = new(outputFile, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
            using (MemoryStream buffer = new())
            {
                await output.CopyToAsync(buffer, 81920, cancellationToken);
                content = buffer.ToArray();
            }
#else
            byte[] content = await File.ReadAllBytesAsync(outputFile, cancellationToken);
#endif

            if (content.Length == 0 ||
                content.Length < PdfSignature.Length ||
                !content.AsSpan(0, PdfSignature.Length).SequenceEqual(PdfSignature))
            {
                throw new ConverterOperationException(
                    ConversionErrorCodes.ConversionOutputInvalid,
                    "Üretilen çıktı geçerli bir PDF değil.");
            }

            return content;
        }

        private static string GetInputExtension(DocumentType sourceType) =>
            FileFormat.OfficeFormats.TryGetValue(sourceType, out FileFormat? format)
                ? format.DefaultExtension
                : throw new ConverterOperationException(
                ConversionErrorCodes.UnsupportedFormat,
                $"LibreOffice motoru {sourceType} formatını desteklemiyor.");

        private static string GetExportFilter(DocumentType sourceType) => sourceType switch
        {
            DocumentType.Xls or DocumentType.Xlsx => "calc_pdf_Export",
            DocumentType.Ppt or DocumentType.Pptx => "impress_pdf_Export",
            _ => "writer_pdf_Export"
        };

        private static string ResolveRuntimeFile(LibreOfficeOptions options, string relativePath, string errorMessage)
        {
            string runtimeRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, options.RuntimeRelativePath));
            return ResolvePathWithinRuntime(runtimeRoot, relativePath, errorMessage);
        }

        private static string ResolvePathWithinRuntime(string runtimeRoot, string relativePath, string errorMessage)
        {
            string resolvedPath = Path.GetFullPath(Path.Combine(runtimeRoot, relativePath));
#if NETSTANDARD2_0
            string rootPrefix = runtimeRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            StringComparison comparison = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            bool outsideRuntime = !resolvedPath.Equals(runtimeRoot, comparison)
                && !resolvedPath.StartsWith(rootPrefix, comparison);
            if (outsideRuntime)
#else
            string relativeToRuntime = Path.GetRelativePath(runtimeRoot, resolvedPath);

            if (relativeToRuntime == ".." ||
                relativeToRuntime.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
#endif
            {
                throw new ConverterOperationException(
                    ConversionErrorCodes.RuntimeNotFound,
                    errorMessage);
            }

            return resolvedPath;
        }

        internal static void ExtractProfileTemplate(string archivePath, string destination, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
#if NETSTANDARD2_0
                ExtractArchive(archivePath, destination, cancellationToken);
#else
                ZipFile.ExtractToDirectory(archivePath, destination, overwriteFiles: true);
#endif
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                throw new ConverterOperationException(
                    ConversionErrorCodes.RuntimeNotFound,
                    $"LibreOffice profil şablonu açılamadı: {ex.Message}",
                    ex);
            }

            cancellationToken.ThrowIfCancellationRequested();
        }

#if NETSTANDARD2_0
        private static void ExtractArchive(string archivePath, string destination, CancellationToken cancellationToken)
        {
            string root = Path.GetFullPath(destination);
            string prefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            StringComparison comparison = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            Directory.CreateDirectory(root);
            using ZipArchive archive = ZipFile.OpenRead(archivePath);
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string target = Path.GetFullPath(Path.Combine(root, entry.FullName));
                if (!target.StartsWith(prefix, comparison))
                    throw new IOException("Profile archive entry escapes the destination directory.");
                if (string.IsNullOrEmpty(entry.Name))
                {
                    Directory.CreateDirectory(target);
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                entry.ExtractToFile(target, overwrite: true);
            }
        }
#endif

        internal static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
