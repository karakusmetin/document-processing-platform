using DocumentProcessing.Core.Models;

namespace DocumentProcessing.Polling;

public sealed record ClaimedConversionJob(ConversionRequest Request, string ClaimToken);
