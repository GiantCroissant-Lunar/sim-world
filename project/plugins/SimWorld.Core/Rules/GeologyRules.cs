using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Rules;

/// <summary>
/// Rules governing geological processes and features using canonical units.
/// </summary>
public static class GeologyRules
{
    /// <summary>
    /// Erosion cell size for simulation grid.
    /// At Earth scale (1 CLU = 1 km), this is 1 km.
    /// </summary>
    public static readonly CanonicalLength ErosionCellSize = new(1.0);

    /// <summary>
    /// Maximum mountain height.
    /// At Earth scale (1 CLU = 1 km), this is 8.8 km (Everest).
    /// </summary>
    public static readonly CanonicalLength MaxMountainHeight = new(8.8);

    /// <summary>
    /// Minimum elevation for mountain classification.
    /// At Earth scale (1 CLU = 1 km), this is 600 meters.
    /// </summary>
    public static readonly CanonicalLength MinMountainElevation = new(0.6);

    /// <summary>
    /// Maximum ocean depth.
    /// At Earth scale (1 CLU = 1 km), this is 11 km (Mariana Trench).
    /// </summary>
    public static readonly CanonicalLength MaxOceanDepth = new(-11.0);

    /// <summary>
    /// Sea level elevation (0 meters reference).
    /// </summary>
    public static readonly CanonicalLength SeaLevel = new(0.0);

    /// <summary>
    /// Continental shelf depth limit.
    /// At Earth scale (1 CLU = 1 km), this is 200 meters.
    /// </summary>
    public static readonly CanonicalLength ContinentalShelfDepth = new(-0.2);

    /// <summary>
    /// Minimum elevation for plateau classification.
    /// At Earth scale (1 CLU = 1 km), this is 1.5 km.
    /// </summary>
    public static readonly CanonicalLength MinPlateauElevation = new(1.5);

    /// <summary>
    /// River gradient threshold for erosion modeling.
    /// Unitless ratio (meters per kilometer).
    /// </summary>
    public const double RiverGradientThreshold = 0.01; // 10 m/km

    /// <summary>
    /// Minimum river length for major river classification.
    /// At Earth scale (1 CLU = 1 km), this is 500 km.
    /// </summary>
    public static readonly CanonicalLength MinMajorRiverLength = new(500.0);

    /// <summary>
    /// Volcanic activity radius for impact zones.
    /// At Earth scale (1 CLU = 1 km), this is 50 km.
    /// </summary>
    public static readonly CanonicalLength VolcanicImpactRadius = new(50.0);

    /// <summary>
    /// Earthquake fault line width for geological modeling.
    /// At Earth scale (1 CLU = 1 km), this is 5 km.
    /// </summary>
    public static readonly CanonicalLength FaultLineWidth = new(5.0);

    /// <summary>
    /// Glacier formation minimum elevation.
    /// At Earth scale (1 CLU = 1 km), this is 2.5 km.
    /// </summary>
    public static readonly CanonicalLength MinGlacierElevation = new(2.5);

    /// <summary>
    /// Coral reef maximum depth.
    /// At Earth scale (1 CLU = 1 km), this is 50 meters.
    /// </summary>
    public static readonly CanonicalLength MaxCoralReefDepth = new(-0.05);

    /// <summary>
    /// Determines if elevation qualifies as mountain.
    /// </summary>
    /// <param name="elevation">Elevation to classify.</param>
    /// <returns>True if elevation is mountainous.</returns>
    public static bool IsMountain(CanonicalLength elevation)
    {
        return elevation >= MinMountainElevation;
    }

    /// <summary>
    /// Determines if elevation qualifies as plateau.
    /// </summary>
    /// <param name="elevation">Elevation to classify.</param>
    /// <returns>True if elevation is plateau.</returns>
    public static bool IsPlateau(CanonicalLength elevation)
    {
        return elevation >= MinPlateauElevation;
    }

    /// <summary>
    /// Determines if elevation is oceanic.
    /// </summary>
    /// <param name="elevation">Elevation to classify.</param>
    /// <returns>True if elevation is below sea level.</returns>
    public static bool IsOceanic(CanonicalLength elevation)
    {
        return elevation < SeaLevel;
    }

    /// <summary>
    /// Determines if depth is within continental shelf.
    /// </summary>
    /// <param name="depth">Ocean depth to classify.</param>
    /// <returns>True if within continental shelf.</returns>
    public static bool IsContinentalShelf(CanonicalLength depth)
    {
        return depth >= ContinentalShelfDepth && depth < SeaLevel;
    }

    /// <summary>
    /// Determines if elevation supports glacier formation.
    /// </summary>
    /// <param name="elevation">Elevation to evaluate.</param>
    /// <returns>True if glaciers can form.</returns>
    public static bool SupportsGlaciers(CanonicalLength elevation)
    {
        return elevation >= MinGlacierElevation;
    }

    /// <summary>
    /// Determines if depth supports coral reefs.
    /// </summary>
    /// <param name="depth">Ocean depth to evaluate.</param>
    /// <returns>True if coral reefs can form.</returns>
    public static bool SupportsCoralReefs(CanonicalLength depth)
    {
        return depth >= MaxCoralReefDepth && depth < SeaLevel;
    }

    /// <summary>
    /// Calculates river gradient from elevation change over distance.
    /// </summary>
    /// <param name="elevationChange">Elevation difference.</param>
    /// <param name="distance">Horizontal distance.</param>
    /// <returns>Gradient as unitless ratio.</returns>
    public static double CalculateRiverGradient(
        CanonicalLength elevationChange,
        CanonicalLength distance)
    {
        if (distance.Value <= 0)
            return 0;

        return Math.Abs(elevationChange.Value / distance.Value);
    }

    /// <summary>
    /// Determines if river gradient causes significant erosion.
    /// </summary>
    /// <param name="gradient">River gradient.</param>
    /// <returns>True if gradient causes erosion.</returns>
    public static bool CausesErosion(double gradient)
    {
        return gradient > RiverGradientThreshold;
    }

    /// <summary>
    /// Gets terrain classification based on elevation.
    /// </summary>
    /// <param name="elevation">Elevation to classify.</param>
    /// <returns>Terrain type.</returns>
    public static TerrainType ClassifyTerrain(CanonicalLength elevation)
    {
        if (elevation >= MinMountainElevation)
            return TerrainType.Mountain;
        else if (elevation >= MinPlateauElevation)
            return TerrainType.Plateau;
        else if (elevation >= SeaLevel)
            return TerrainType.Plains;
        else if (elevation >= ContinentalShelfDepth)
            return TerrainType.ContinentalShelf;
        else
            return TerrainType.DeepOcean;
    }

    /// <summary>
    /// Gets ocean depth classification.
    /// </summary>
    /// <param name="depth">Ocean depth (negative values).</param>
    /// <returns>Ocean depth category.</returns>
    public static OceanDepth ClassifyOceanDepth(CanonicalLength depth)
    {
        if (depth >= SeaLevel)
            return OceanDepth.Land;
        else if (depth >= ContinentalShelfDepth)
            return OceanDepth.Shelf;
        else if (depth >= new CanonicalLength(-2.0))
            return OceanDepth.Shallow;
        else if (depth >= new CanonicalLength(-6.0))
            return OceanDepth.Medium;
        else
            return OceanDepth.Deep;
    }

    /// <summary>
    /// Validates that mountain height is within realistic bounds.
    /// </summary>
    /// <param name="height">Mountain height to validate.</param>
    /// <returns>True if height is realistic.</returns>
    public static bool IsValidMountainHeight(CanonicalLength height)
    {
        return height >= MinMountainElevation && height <= MaxMountainHeight;
    }

    /// <summary>
    /// Validates that ocean depth is within realistic bounds.
    /// </summary>
    /// <param name="depth">Ocean depth to validate (negative).</param>
    /// <returns>True if depth is realistic.</returns>
    public static bool IsValidOceanDepth(CanonicalLength depth)
    {
        return depth <= SeaLevel && depth >= MaxOceanDepth;
    }
}

/// <summary>
/// Types of terrain based on elevation.
/// </summary>
public enum TerrainType
{
    /// <summary>
    /// Deep ocean areas, below 2 km depth.
    /// </summary>
    DeepOcean,

    /// <summary>
    /// Continental shelf areas, 0-200m depth.
    /// </summary>
    ContinentalShelf,

    /// <summary>
    /// Flat or gently rolling land areas.
    /// </summary>
    Plains,

    /// <summary>
    /// Elevated flat areas, above 1.5 km elevation.
    /// </summary>
    Plateau,

    /// <summary>
    /// Mountainous terrain, above 600m elevation.
    /// </summary>
    Mountain
}

/// <summary>
/// Ocean depth classifications.
/// </summary>
public enum OceanDepth
{
    /// <summary>
    /// Not ocean - above sea level.
    /// </summary>
    Land,

    /// <summary>
    /// Continental shelf, 0-200m depth.
    /// </summary>
    Shelf,

    /// <summary>
    /// Shallow ocean, 200m-2km depth.
    /// </summary>
    Shallow,

    /// <summary>
    /// Medium depth ocean, 2km-6km depth.
    /// </summary>
    Medium,

    /// <summary>
    /// Deep ocean, below 6km depth.
    /// </summary>
    Deep
}
