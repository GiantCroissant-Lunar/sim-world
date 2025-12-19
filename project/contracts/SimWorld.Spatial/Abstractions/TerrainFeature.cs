using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Represents a terrain feature in the world with canonical spatial properties
/// and both primordial and cultural naming.
/// </summary>
public record TerrainFeature
{
    /// <summary>
    /// Unique identifier for the terrain feature.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Type of terrain feature (mountain, river, forest, etc.).
    /// </summary>
    public required TerrainType Type { get; init; }

    /// <summary>
    /// Tick when this terrain feature was formed.
    /// </summary>
    public required CanonicalTick FormedTick { get; init; }

    /// <summary>
    /// Position of the terrain feature in canonical coordinates.
    /// </summary>
    public required Point2D<CanonicalLength> Position { get; init; }

    /// <summary>
    /// Elevation of the terrain feature in canonical units.
    /// </summary>
    public required CanonicalLength Elevation { get; init; }

    /// <summary>
    /// Primordial "true name" assigned at formation.
    /// Generated before any culture exists.
    /// Example: "Kâroth-ûr" (Great Fire Mountain).
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// Cultural names given by different peoples.
    /// Key = cultureId, Value = local name.
    /// Example: { "culture_elvish": "Orodruin" }
    /// </summary>
    public Dictionary<string, string> CulturalNames { get; init; } = new();

    /// <summary>
    /// Optional semantic meaning of the primordial name.
    /// </summary>
    public string? Meaning { get; init; }

    /// <summary>
    /// Optional size or area of the terrain feature.
    /// </summary>
    public CanonicalArea? Area { get; init; }
}

/// <summary>
/// Types of terrain features that can exist in the world.
/// </summary>
public enum TerrainType
{
    Mountain,
    Hill,
    Valley,
    River,
    Lake,
    Forest,
    Desert,
    Plain,
    Swamp,
    Glacier,
    Volcano,
    Canyon,
    Coastline,
    Island
}

/// <summary>
/// Point in 2D space using canonical units.
/// </summary>
public record Point2D<T>(T X, T Y) where T : notnull;
