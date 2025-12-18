using SimWorld.Spatial.Abstractions;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Scale presets for different world types.
/// </summary>
public static class WorldScalePresets
{
    /// <summary>
    /// Earth-like planetary scale (1 CLU = 1 km).
    /// </summary>
    public static readonly CanonicalScale EarthLike = new()
    {
        LengthInMeters = 1000.0,
        WorldRadius = new CanonicalLength(6371.0),
        GravityInMetersPerSecondSquared = 9.81,
        WorldExtent = CanonicalExtent.Centered(6371.0)
    };

    /// <summary>
    /// Regional map scale (1 CLU = 100 m).
    /// Good for detailed terrain and tactical views.
    /// </summary>
    public static readonly CanonicalScale Regional = new()
    {
        LengthInMeters = 100.0,
        WorldRadius = new CanonicalLength(63710.0),
        GravityInMetersPerSecondSquared = 9.81,
        WorldExtent = CanonicalExtent.Centered(1000.0) // 100 km region
    };

    /// <summary>
    /// Continental map scale (1 CLU = 10 km).
    /// Good for high-level strategic views.
    /// </summary>
    public static readonly CanonicalScale Continental = new()
    {
        LengthInMeters = 10000.0,
        WorldRadius = new CanonicalLength(637.1),
        GravityInMetersPerSecondSquared = 9.81,
        WorldExtent = CanonicalExtent.Centered(637.1)
    };

    /// <summary>
    /// Small fantasy world (1 CLU = 1 km, but smaller radius).
    /// ~1000 km radius planet.
    /// </summary>
    public static readonly CanonicalScale SmallWorld = new()
    {
        LengthInMeters = 1000.0,
        WorldRadius = new CanonicalLength(1000.0),
        GravityInMetersPerSecondSquared = 4.0, // Lower gravity
        WorldExtent = CanonicalExtent.Centered(1000.0)
    };

    /// <summary>
    /// Large fantasy world (1 CLU = 1 km, larger radius).
    /// ~20,000 km radius planet.
    /// </summary>
    public static readonly CanonicalScale LargeWorld = new()
    {
        LengthInMeters = 1000.0,
        WorldRadius = new CanonicalLength(20000.0),
        GravityInMetersPerSecondSquared = 15.0, // Higher gravity
        WorldExtent = CanonicalExtent.Centered(20000.0)
    };
}
