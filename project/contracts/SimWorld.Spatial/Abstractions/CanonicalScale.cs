namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Defines how canonical spatial units map to real-world measurements.
/// Stored in WorldMetadata and used for import/export/display.
/// </summary>
public record CanonicalScale
{
    /// <summary>
    /// Length of 1 CLU in meters.
    /// Example: 1000.0 means 1 CLU = 1 kilometer.
    /// </summary>
    public required double LengthInMeters { get; init; }

    /// <summary>
    /// Approximate radius of this world in canonical units.
    /// Useful for converting lat/lon or Earth-sized assumptions.
    /// Example: 6371.0 for Earth-like world where 1 CLU = 1 km.
    /// </summary>
    public required CanonicalLength WorldRadius { get; init; }

    /// <summary>
    /// Optional: average surface gravity in m/s², if needed for physics.
    /// Earth = 9.81 m/s².
    /// </summary>
    public double? GravityInMetersPerSecondSquared { get; init; }

    /// <summary>
    /// Optional: world surface area in canonical area units.
    /// Derived from WorldRadius if not specified.
    /// </summary>
    public CanonicalArea? SurfaceArea { get; init; }

    /// <summary>
    /// Canonical extent of the world for tile schema mapping.
    /// Defines the bounding box in canonical units.
    /// Used by BruTile to map world coordinates to tile XYZ indices.
    /// </summary>
    public required CanonicalExtent WorldExtent { get; init; }
}
