using System;
using System.Collections.Generic;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization.Models;

/// <summary>
/// Describes a snapshot of world state at a specific canonical tick.
/// </summary>
public sealed record WorldSnapshot
{
    /// <summary>
    /// Snapshot identifier, typically of the form "snapshot_{worldId}_{tick}".
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Identifier of the world this snapshot belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Canonical tick this snapshot represents.
    /// </summary>
    public required CanonicalTick Tick { get; init; }

    /// <summary>
    /// Real-world timestamp when the snapshot was created.
    /// </summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// World-level hash representing the aggregate state of all domain chains at this snapshot's tick.
    /// This is computed as a Merkle-style root over the latest event hash from each domain chain,
    /// sorted by domain name. When populated, this value matches the output of
    /// <see cref="SimWorld.Storage.IEventStore.ComputeWorldHashAsync"/> at the snapshot tick.
    /// </summary>
    /// <remarks>
    /// This hash can be used to verify that the event chains have not been modified since the
    /// snapshot was taken. An empty string indicates the hash was not computed (e.g., when
    /// the snapshot service was not configured with an event store).
    /// </remarks>
    public required string LastEventHash { get; init; }

    /// <summary>
    /// Total number of events applied up to and including this snapshot.
    /// </summary>
    public required int EventCount { get; init; }

    /// <summary>
    /// Deterministic hashes for each materialized collection at this tick.
    /// Key = collection name, Value = hash.
    /// </summary>
    public required Dictionary<string, string> CollectionHashes { get; init; }

    /// <summary>
    /// Snapshot type (full, incremental, or layer-specific).
    /// </summary>
    public required SnapshotType Type { get; init; }

    /// <summary>
    /// Size of the compressed snapshot payload in bytes.
    /// </summary>
    public required long CompressedSizeBytes { get; init; }

    /// <summary>
    /// Sim-World version that created this snapshot (e.g., "1.2.0").
    /// Used for compatibility checks during snapshot restoration.
    /// </summary>
    public required string SimWorldVersion { get; init; }

    /// <summary>
    /// Schema versions for each collection in the snapshot.
    /// Key: Collection name, Value: Schema version number.
    /// Used for migration when loading older snapshots.
    /// </summary>
    public required Dictionary<string, int> CollectionSchemaVersions { get; init; }
}
