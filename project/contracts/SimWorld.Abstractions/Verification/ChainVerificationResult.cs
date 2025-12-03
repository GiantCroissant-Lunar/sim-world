using System;

namespace SimWorld.Abstractions.Verification;

/// <summary>
/// Summarizes the result of verifying hash-chain integrity for a world.
/// </summary>
public sealed record ChainVerificationResult
{
    /// <summary>
    /// Identifier of the world whose chains were verified.
    /// </summary>
    public string WorldId { get; init; } = string.Empty;

    /// <summary>
    /// Indicates whether all inspected chains are valid.
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// Total number of events considered during verification.
    /// </summary>
    public int TotalEvents { get; init; }

    /// <summary>
    /// Number of events that were actually verified before the process
    /// completed or stopped at the first failure.
    /// </summary>
    public int VerifiedEvents { get; init; }

    /// <summary>
    /// Identifier of the first invalid event, if any, represented as a
    /// <see cref="Guid"/> when the event identifier can be parsed as such.
    /// </summary>
    public Guid? FirstInvalidEventId { get; init; }

    /// <summary>
    /// Optional diagnostic message describing the verification outcome.
    /// </summary>
    public string? ErrorMessage { get; init; }
}
