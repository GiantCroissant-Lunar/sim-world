namespace SimWorld.Abstractions;

/// <summary>
/// Represents a persisted simulation world and its high-level metadata.
/// </summary>
public sealed record World
{
    /// <summary>
    /// Identifier of the world (for example, "world_001").
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Seed used when creating the world.
    /// </summary>
    public required int Seed { get; init; }

    /// <summary>
    /// Current canonical tick of the simulation for this world.
    /// </summary>
    public required long CurrentTick { get; init; }

    /// <summary>
    /// Current simulation phase (for example, "Geological", "Biological", "Cultural").
    /// </summary>
    public required string CurrentPhase { get; init; }

    /// <summary>
    /// Hash of the genesis event for this world.
    /// </summary>
    public required string GenesisHash { get; init; }

    /// <summary>
    /// Hash of the latest event in the world's hash chain.
    /// </summary>
    public required string CurrentHash { get; init; }

    /// <summary>
    /// Unix timestamp (seconds since epoch) when the world was created.
    /// </summary>
    public required long CreatedAt { get; init; }

    /// <summary>
    /// Unix timestamp (seconds since epoch) when the world was last updated.
    /// </summary>
    public required long UpdatedAt { get; init; }
}
