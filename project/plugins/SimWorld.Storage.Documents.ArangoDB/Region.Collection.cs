using ArangoDB.Client;
using SimWorld.Spatial.Abstractions;
using System.Diagnostics.CodeAnalysis;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// ArangoDB document for Region entities.
/// </summary>
[CollectionProperty(CollectionName = "regions")]
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by ArangoDB client via reflection/serialization.")]
internal sealed class ArangoRegionDocument
{
    /// <summary>
    /// Document key (RegionId).
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public required string Key { get; init; }

    /// <summary>
    /// Region ID.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// World ID.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Hierarchy level.
    /// </summary>
    public required int Level { get; init; }

    /// <summary>
    /// Parent region ID.
    /// </summary>
    public string? ParentId { get; init; }

    /// <summary>
    /// Child region IDs.
    /// </summary>
    public required List<string> ChildIds { get; init; }

    /// <summary>
    /// Neighboring region IDs.
    /// </summary>
    public required List<string> NeighborIds { get; init; }

    /// <summary>
    /// Generator/centroid point.
    /// </summary>
    public required Point2 Site { get; init; }

    /// <summary>
    /// Polygon boundary vertices.
    /// </summary>
    public required List<Point2> Vertices { get; init; }

    /// <summary>
    /// Region area in canonical units.
    /// </summary>
    public required double Area { get; init; }

    /// <summary>
    /// Underlying Voronoi cell IDs.
    /// </summary>
    public List<int>? VoronoiCellIds { get; init; }

    /// <summary>
    /// Tick when region was formed.
    /// </summary>
    public required long FormedTick { get; init; }

    /// <summary>
    /// Tick when region was dissolved.
    /// </summary>
    public long? DissolvedTick { get; init; }

    /// <summary>
    /// Current status.
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Type of region.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// Optional biome classification.
    /// </summary>
    public string? Biome { get; init; }

    /// <summary>
    /// Schema version.
    /// </summary>
    public required int SchemaVersion { get; init; }
}
