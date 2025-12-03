namespace SimWorld.Abstractions.Causality;

/// <summary>
/// Controls propagation of causal chains to prevent infinite cascades.
/// See RFC-010 §7 for propagation control specification.
/// </summary>
public interface IPropagationController
{
    /// <summary>
    /// Global maximum depth for any causal chain.
    /// </summary>
    int GlobalMaxDepth { get; }

    /// <summary>
    /// Maximum number of events allowed in a single causal chain.
    /// </summary>
    int MaxEventsPerChain { get; }

    /// <summary>
    /// Maximum duration allowed for processing a causal chain.
    /// </summary>
    TimeSpan MaxChainDuration { get; }

    /// <summary>
    /// Determines if a causal chain should continue propagating.
    /// </summary>
    /// <param name="chainId">The causal chain ID.</param>
    /// <param name="currentDepth">Current depth in the chain.</param>
    /// <returns>True if propagation should continue, false if it should stop.</returns>
    bool ShouldContinue(string chainId, int currentDepth);

    /// <summary>
    /// Records that an event has been added to a chain.
    /// </summary>
    /// <param name="chainId">The causal chain ID.</param>
    void RecordEvent(string chainId);

    /// <summary>
    /// Marks a causal chain as complete.
    /// </summary>
    /// <param name="chainId">The causal chain ID.</param>
    void CompleteChain(string chainId);

    /// <summary>
    /// Gets statistics about a causal chain.
    /// </summary>
    /// <param name="chainId">The causal chain ID.</param>
    /// <returns>Chain statistics, or null if chain not found.</returns>
    ChainStatistics? GetChainStatistics(string chainId);
}

/// <summary>
/// Statistics about a causal chain's execution.
/// </summary>
public sealed record ChainStatistics
{
    /// <summary>
    /// The causal chain ID.
    /// </summary>
    public required string ChainId { get; init; }

    /// <summary>
    /// Number of events in this chain.
    /// </summary>
    public required int EventCount { get; init; }

    /// <summary>
    /// Current depth of the chain.
    /// </summary>
    public required int CurrentDepth { get; init; }

    /// <summary>
    /// When the chain started processing.
    /// </summary>
    public required DateTimeOffset StartTime { get; init; }

    /// <summary>
    /// Whether the chain is still active.
    /// </summary>
    public required bool IsActive { get; init; }

    /// <summary>
    /// Reason the chain was stopped, if applicable.
    /// </summary>
    public string? StopReason { get; init; }
}
