using System;
using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// Storage-specific DTO for persisting <see cref="SimWorld.Storage.WorldSnapshot"/>
/// documents in the ArangoDB <c>snapshots</c> collection.
/// </summary>
[CollectionProperty(CollectionName = "snapshots")]
public sealed class ArangoWorldSnapshotDocument
{
    /// <summary>
    /// Optional logical identifier for the snapshot document. This does not
    /// map to the ArangoDB document key; snapshots are addressed primarily
    /// by <see cref="WorldId"/> and <see cref="Tick"/>.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    public string WorldId { get; set; } = string.Empty;

    public long Tick { get; set; }

    public string ChainHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Serialized JSON representation of the world state at the time of the
    /// snapshot. The domain model exposes this as a <see cref="System.Text.Json.JsonDocument"/>.
    /// </summary>
    public string State { get; set; } = "{}";
}
