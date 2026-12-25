namespace DocumentProcessing.Core.Abstractions;

/// <summary>Declares a converter's compressed input limit before the host buffers its source.</summary>
public interface IConverterInputLimit
{
    /// <summary>Maximum source byte count accepted by this converter.</summary>
    long MaxInputBytes { get; }

    /// <summary>Standard error code returned when this limit is exceeded.</summary>
    string InputLimitErrorCode { get; }
}
