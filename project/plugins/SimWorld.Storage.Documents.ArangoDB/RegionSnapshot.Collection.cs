using ArangoDB.Client;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using System.Diagnostics.CodeAnalysis;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// ArangoDB document for RegionSnapshot entities.
/// This implements the region_snapshots collection specified in RFC-008 §3.3.
/// </summary>
[CollectionProperty(CollectionName = "region_snapshots")]
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by ArangoDB client via reflection/serialization.")]
internal sealed class ArangoRegionSnapshotDocument
{
    /// <summary>
    /// Document key (snapshot ID).
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public required string Key { get; init; }

    /// <summary>
    /// Snapshot ID.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Region ID this snapshot is for.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// World ID.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Tick when this snapshot was taken.
    /// </summary>
    public required long SnapshotTick { get; init; }

    /// <summary>
    /// Region data at the time of snapshot.
    /// </summary>
    public required List<Point2> Vertices { get; init; }

    /// <summary>
    /// Region area at the time of snapshot.
    /// </summary>
    public required double Area { get; init; }

    /// <summary>
    /// Region status at the time of snapshot.
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Region type at the time of snapshot.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// Optional metadata about the snapshot.
    /// </summary>
    public string? Metadata { get; init; }
}
