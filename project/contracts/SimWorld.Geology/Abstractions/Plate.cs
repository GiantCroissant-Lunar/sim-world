using System.Collections.Generic;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Geology.Abstractions;

/// <summary>
/// Represents a tectonic plate with physical properties and history.
/// </summary>
public sealed record Plate
{
    /// <summary>
    /// Unique identifier for the plate (e.g., "plate_001").
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// World identifier this plate belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Center position of the plate in canonical coordinates.
    /// </summary>
    public required Point2D<CanonicalLength> Center { get; init; }

    /// <summary>
    /// Velocity vector representing drift direction and speed in canonical
    /// length units per tick.
    /// </summary>
    public required Point2D<CanonicalLength> Velocity { get; init; }

    /// <summary>
    /// Density of the plate material (unitless relative value).
    /// Higher values indicate denser plates (e.g., oceanic plates).
    /// Lower values indicate less dense plates (e.g., continental plates).
    /// </summary>
    public required float Density { get; init; }

    /// <summary>
    /// Base elevation of the plate in canonical length units.
    /// </summary>
    public required CanonicalLength ElevationBase { get; init; }

    /// <summary>
    /// Simulation tick when this plate was formed.
    /// </summary>
    public required CanonicalTick FormedTick { get; init; }

    /// <summary>
    /// Boundary segment identifiers that define the edges of this plate.
    /// </summary>
    public required List<string> BoundaryIds { get; init; }
}
