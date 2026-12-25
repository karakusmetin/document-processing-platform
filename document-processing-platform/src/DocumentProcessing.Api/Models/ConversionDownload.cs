using DocumentProcessing.Core.Models;

namespace DocumentProcessing.Api.Models;

public sealed record ConversionDownload(
    Guid JobId,
    string OutputPath,
    string DownloadFileName,
    ConversionExecutionResult Execution);
