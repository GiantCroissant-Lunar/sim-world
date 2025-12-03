using SimWorld.Abstractions.Time;

namespace SimWorld.Abstractions.Space;

/// <summary>
/// Unified region identifier used across all domain layers.
/// Format: "region_{worldId}_{hierarchyPath}"
/// Example: "region_world001_0.3.2" (L0=0, L1=3, L2=2)
/// </summary>
public readonly record struct RegionId(string Value)
{
    /// <summary>
    /// Creates a RegionId from world ID and hierarchy path.
    /// </summary>
    public static RegionId Create(string worldId, params int[] hierarchyPath)
    {
        var path = string.Join(".", hierarchyPath);
        return new RegionId($"region_{worldId}_{path}");
    }

    /// <summary>
    /// Gets the hierarchy level of this region (0-based).
    /// </summary>
    public int Level
    {
        get
        {
            var parts = Value.Split('_');
            return parts.Length > 2 ? parts[2].Split('.').Length - 1 : 0;
        }
    }

    /// <summary>
    /// Gets the parent region ID, or null if this is a root region.
    /// </summary>
    public RegionId? Parent
    {
        get
        {
            if (Level == 0) return null;
            var lastDot = Value.LastIndexOf('.');
            return lastDot > 0 ? new RegionId(Value[..lastDot]) : null;
        }
    }

    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>
/// Status of a region in the simulation.
/// </summary>
public enum RegionStatus
{
    /// <summary>
    /// Region is currently active.
    /// </summary>
    Active,

    /// <summary>
    /// Region has been merged into another region.
    /// </summary>
    Merged,

    /// <summary>
    /// Region has been split into child regions.
    /// </summary>
    Split,

    /// <summary>
    /// Region has been dissolved/removed.
    /// </summary>
    Dissolved
}

/// <summary>
/// Types of regions in the simulation.
/// </summary>
public enum RegionType
{
    /// <summary>
    /// Base topology from Voronoi tessellation.
    /// </summary>
    VoronoiCell,

    /// <summary>
    /// Geology layer (L0) - tectonic plate.
    /// </summary>
    TectonicPlate,

    /// <summary>
    /// Climate layer - climate zone.
    /// </summary>
    ClimateZone,

    /// <summary>
    /// Species layer - biome.
    /// </summary>
    Biome,

    /// <summary>
    /// Political/cultural macro region (L1).
    /// </summary>
    Realm,

    /// <summary>
    /// Political sub-region (L2).
    /// </summary>
    Province,

    /// <summary>
    /// Local area (L2-L3).
    /// </summary>
    District,

    /// <summary>
    /// Hydrology layer - watershed.
    /// </summary>
    Watershed,

    /// <summary>
    /// Tactical overlay (L3+).
    /// </summary>
    GridCell
}

/// <summary>
/// A 2D point in canonical units.
/// </summary>
public readonly record struct Point2(double X, double Y);

/// <summary>
/// A spatial region in the world. Core entity for all spatial operations.
/// All spatial values (Area, Site coordinates, Vertices) are in canonical units.
/// See RFC-004 and RFC-008 for specifications.
/// </summary>
public sealed record Region
{
    /// <summary>
    /// Unique identifier for the region.
    /// </summary>
    public required RegionId Id { get; init; }

    /// <summary>
    /// The world this region belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Hierarchy level (0 for top-level, increasing for children).
    /// </summary>
    public required int Level { get; init; }

    /// <summary>
    /// Parent region ID (null for L0 regions).
    /// </summary>
    public RegionId? ParentId { get; init; }

    /// <summary>
    /// Child region IDs (empty if not subdivided).
    /// </summary>
    public IReadOnlyList<RegionId> ChildIds { get; init; } = Array.Empty<RegionId>();

    /// <summary>
    /// Neighboring region IDs.
    /// </summary>
    public IReadOnlyList<RegionId> NeighborIds { get; init; } = Array.Empty<RegionId>();

    /// <summary>
    /// Generator/centroid point in canonical length units (CLU).
    /// </summary>
    public required Point2 Site { get; init; }

    /// <summary>
    /// Polygon boundary vertices in canonical length units (CLU).
    /// </summary>
    public IReadOnlyList<Point2> Vertices { get; init; } = Array.Empty<Point2>();

    /// <summary>
    /// Region area in canonical area units (CLU²).
    /// </summary>
    public required CanonicalArea Area { get; init; }

    /// <summary>
    /// Underlying Voronoi cell IDs (for L0-L2 regions).
    /// </summary>
    public IReadOnlyList<int>? VoronoiCellIds { get; init; }

    /// <summary>
    /// Tick when this region was formed.
    /// </summary>
    public required CanonicalTick FormedTick { get; init; }

    /// <summary>
    /// Tick when this region was dissolved (null if still active).
    /// </summary>
    public CanonicalTick? DissolvedTick { get; init; }

    /// <summary>
    /// Current status of the region.
    /// </summary>
    public required RegionStatus Status { get; init; }

    /// <summary>
    /// Type/classification of the region.
    /// </summary>
    public required RegionType Type { get; init; }

    /// <summary>
    /// Optional biome classification for the region.
    /// </summary>
    public string? Biome { get; init; }

    /// <summary>
    /// Schema version for migration support.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}
