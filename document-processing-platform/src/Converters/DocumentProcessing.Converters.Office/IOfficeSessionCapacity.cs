namespace DocumentProcessing.Converters.Office;

/// <summary>Point-in-time hint for dispatchers. This does not acquire a session.</summary>
public interface IOfficeSessionCapacity
{
    /// <param name="outstanding">Office jobs already dispatched by this pool's owner,
    /// including those currently converting. Use zero for an untracked pool.</param>
    OfficeAvailability GetAvailability(int outstanding = 0);
}

public enum OfficeAvailability
{
    /// <summary>A started session can accept work, or the provider uses per-call processes.</summary>
    Available,
    /// <summary>Another job can run but may require starting a process.</summary>
    CanExpand,
    /// <summary>All slots are committed. Prefer work that does not require Office.</summary>
    Full
}
