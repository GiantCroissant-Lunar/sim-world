using ArangoDB.Client;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using System.Diagnostics.CodeAnalysis;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// ArangoDB document for RegionBoundary entities.
/// </summary>
[CollectionProperty(CollectionName = "region_borders")]
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by ArangoDB client via reflection/serialization.")]
internal sealed class ArangoRegionBoundaryDocument
{
    /// <summary>
    /// Document key (boundary ID).
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public required string Key { get; init; }

    /// <summary>
    /// Boundary ID.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Source region ID.
    /// </summary>
    public required string FromRegionId { get; init; }

    /// <summary>
    /// Target region ID.
    /// </summary>
    public required string ToRegionId { get; init; }

    /// <summary>
    /// Geometry of the edge as a polyline.
    /// </summary>
    public required List<Point2> EdgeVertices { get; init; }

    /// <summary>
    /// Length of the edge in canonical units.
    /// </summary>
    public required double Length { get; init; }

    /// <summary>
    /// Classification of the boundary.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// Tick when this boundary was formed.
    /// </summary>
    public required long FormedTick { get; init; }

    /// <summary>
    /// Tick when this boundary was dissolved.
    /// </summary>
    public long? DissolvedTick { get; init; }
}
