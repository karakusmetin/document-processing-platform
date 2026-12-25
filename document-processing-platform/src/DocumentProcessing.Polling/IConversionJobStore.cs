using DocumentProcessing.Core.Models;

namespace DocumentProcessing.Polling;

public interface IConversionJobStore
{
    /// <summary>Atomically claims one eligible job, or returns null when none is available.</summary>
    /// <remarks>
    /// The adapter owns lease recovery and retry policy. Keep the job ID stable across attempts.
    /// When claims can overlap after lease expiry, stage artifacts per claim and fence publication in SaveResultAsync.
    /// </remarks>
    Task<ClaimedConversionJob?> TryClaimAsync(CancellationToken cancellationToken);

    /// <summary>Records the outcome only if the claim is still current.</summary>
    /// <remarks>The adapter must make result writes idempotent for the same claim.</remarks>
    Task SaveResultAsync(
        ClaimedConversionJob job,
        ConversionExecutionResult result,
        CancellationToken cancellationToken);
}
