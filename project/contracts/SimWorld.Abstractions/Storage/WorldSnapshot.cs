using System;
using System.Text.Json;

namespace SimWorld.Storage;

/// <summary>
/// Represents a snapshot of world state at a specific simulation tick.
/// Snapshots are used to accelerate event replay by avoiding reprocessing
/// the entire event stream from genesis.
/// </summary>
public sealed record WorldSnapshot
{
    /// <summary>
    /// Identifier of the world this snapshot belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Simulation tick at which this snapshot was taken.
    /// </summary>
    public required long Tick { get; init; }

    /// <summary>
    /// Merkle root or aggregate hash representing the hash-chain state
    /// for the world at this tick.
    /// This value should match the world-level hash computed by
    /// <see cref="IEventStore.ComputeWorldHashAsync"/> for the same world
    /// and tick, ensuring consistency between snapshot metadata and the
    /// underlying event store.
    /// </summary>
    public required string ChainHash { get; init; }

    /// <summary>
    /// Real-world timestamp when this snapshot was created.
    /// </summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Serialized world state at the time of the snapshot.
    /// Implementations are responsible for defining the structure
    /// of this document and ensuring it can be used for replay.
    /// </summary>
    public required JsonDocument State { get; init; }
}
