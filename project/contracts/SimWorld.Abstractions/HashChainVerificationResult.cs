namespace SimWorld.Abstractions;

/// <summary>
/// Represents the result of verifying hash chain integrity for a world's event stream.
/// </summary>
public sealed class HashChainVerificationResult
{
    /// <summary>
    /// Identifier of the world whose chain was verified.
    /// </summary>
    public string? WorldId { get; init; }

    /// <summary>
    /// Indicates whether the hash chain is valid for all inspected events.
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// Total number of events inspected during verification.
    /// </summary>
    public long EventsChecked { get; init; }

    /// <summary>
    /// Identifier of the first event where corruption was detected, if any.
    /// </summary>
    public string? FirstCorruptedEventId { get; init; }

    /// <summary>
    /// Zero-based index of the first corrupted event within the inspected sequence, if known.
    /// </summary>
    public long? FirstCorruptedEventIndex { get; init; }

    /// <summary>
    /// Optional diagnostic message describing the verification outcome.
    /// </summary>
    public string? Message { get; init; }
}
