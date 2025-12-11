namespace SimWorld.Hydrology.Abstractions;

/// <summary>
/// Represents a river segment as an edge between two Voronoi cells/regions.
/// Rivers are modeled as graph edges aligned with the underlying spatial graph.
/// </summary>
/// <remarks>
/// A river system is composed of multiple segments flowing from source to mouth.
/// Each segment connects two regions, following Voronoi cell boundaries.
/// </remarks>
public record RiverSegment
{
    /// <summary>
    /// Unique identifier for this river segment.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Source Voronoi cell/region identifier (upstream).
    /// </summary>
    public required string SourceRegionId { get; init; }

    /// <summary>
    /// Destination Voronoi cell/region identifier (downstream).
    /// </summary>
    public required string TargetRegionId { get; init; }

    /// <summary>
    /// The Voronoi edge ID that this river segment follows.
    /// Links hydrology to the underlying spatial graph.
    /// </summary>
    public required int VoronoiEdgeId { get; init; }

    /// <summary>
    /// Water volume flow rate in cubic meters per second (m³/s).
    /// </summary>
    public required float Volume { get; init; }

    /// <summary>
    /// Sediment load concentration in kilograms per cubic meter (kg/m³).
    /// </summary>
    public required float SedimentLoad { get; init; }

    /// <summary>
    /// Parent river system identifier that this segment belongs to.
    /// Multiple segments with the same RiverId form a complete river.
    /// </summary>
    public required string RiverId { get; init; }
}
