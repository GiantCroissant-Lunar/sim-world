using SimWorld.Abstractions;
using SimWorld.Abstractions.Space;
using SimWorld.Time;

namespace SimWorld.Core.Events.Terrain;

/// <summary>
/// Event emitted when a terrain feature is formed in the world.
/// Includes the primordial "true name" assigned at formation.
/// </summary>
public record TerrainFormedEvent
{
    /// <summary>
    /// Type of terrain feature formed.
    /// </summary>
    public required TerrainType Type { get; init; }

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
    /// Semantic meaning of the primordial name.
    /// </summary>
    public required string Meaning { get; init; }

    /// <summary>
    /// Position of the terrain feature in canonical coordinates.
    /// </summary>
    public required Point2D<CanonicalLength> Position { get; init; }

    /// <summary>
    /// Optional area of the terrain feature.
    /// </summary>
    public CanonicalArea? Area { get; init; }
}
