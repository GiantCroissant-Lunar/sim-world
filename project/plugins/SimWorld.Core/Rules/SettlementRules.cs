using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Rules;

/// <summary>
/// Rules governing settlement placement and development using canonical units.
/// </summary>
public static class SettlementRules
{
    /// <summary>
    /// Minimum distance between major settlements.
    /// At Earth scale (1 CLU = 1 km), this is 10 km.
    /// At regional scale (1 CLU = 100 m), this is 1 km.
    /// </summary>
    public static readonly CanonicalLength MinTownSpacing = new(10.0);

    /// <summary>
    /// Minimum distance between villages and hamlets.
    /// At Earth scale (1 CLU = 1 km), this is 3 km.
    /// </summary>
    public static readonly CanonicalLength MinVillageSpacing = new(3.0);

    /// <summary>
    /// Minimum distance between settlements of any type.
    /// At Earth scale (1 CLU = 1 km), this is 1 km.
    /// </summary>
    public static readonly CanonicalLength MinAnySettlementSpacing = new(1.0);

    /// <summary>
    /// Maximum distance from a settlement to fresh water sources.
    /// At Earth scale (1 CLU = 1 km), this is 2 km.
    /// </summary>
    public static readonly CanonicalLength MaxDistanceToWater = new(2.0);

    /// <summary>
    /// Minimum elevation for settlement placement (in canonical units).
    /// At Earth scale (1 CLU = 1 km), this is 500 meters.
    /// </summary>
    public static readonly CanonicalLength MinSettlementElevation = new(0.5);

    /// <summary>
    /// Maximum elevation for settlement placement (in canonical units).
    /// At Earth scale (1 CLU = 1 km), this is 3000 meters.
    /// </summary>
    public static readonly CanonicalLength MaxSettlementElevation = new(3.0);

    /// <summary>
    /// Minimum population threshold for town classification.
    /// </summary>
    public const int MinTownPopulation = 1000;

    /// <summary>
    /// Minimum population threshold for city classification.
    /// </summary>
    public const int MinCityPopulation = 10000;

    /// <summary>
    /// Minimum population threshold for metropolis classification.
    /// </summary>
    public const int MinMetropolisPopulation = 100000;

    /// <summary>
    /// Minimum agricultural area required per person.
    /// At Earth scale (1 CLU = 1 km), this is 0.5 km² per person.
    /// </summary>
    public static readonly CanonicalArea MinAgriculturalAreaPerPerson = new(0.5);

    /// <summary>
    /// Maximum travel distance for daily commuting.
    /// At Earth scale (1 CLU = 1 km), this is 20 km.
    /// </summary>
    public static readonly CanonicalLength MaxDailyCommuteDistance = new(20.0);

    /// <summary>
    /// Minimum area for a village settlement.
    /// At Earth scale (1 CLU = 1 km), this is 0.1 km².
    /// </summary>
    public static readonly CanonicalArea MinVillageArea = new(0.1);

    /// <summary>
    /// Minimum area for a town settlement.
    /// At Earth scale (1 CLU = 1 km), this is 1 km².
    /// </summary>
    public static readonly CanonicalArea MinTownArea = new(1.0);

    /// <summary>
    /// Minimum area for a city settlement.
    /// At Earth scale (1 CLU = 1 km), this is 10 km².
    /// </summary>
    public static readonly CanonicalArea MinCityArea = new(10.0);

    /// <summary>
    /// Determines if two settlements are too close together.
    /// </summary>
    /// <param name="distance">Distance between settlements.</param>
    /// <param name="settlementType1">Type of first settlement.</param>
    /// <param name="settlementType2">Type of second settlement.</param>
    /// <returns>True if settlements are too close.</returns>
    public static bool AreSettlementsTooClose(
        CanonicalLength distance,
        SettlementType settlementType1,
        SettlementType settlementType2)
    {
        // Major settlements require more spacing
        if (IsMajorSettlement(settlementType1) && IsMajorSettlement(settlementType2))
        {
            return distance < MinTownSpacing;
        }

        // Any settlement spacing
        return distance < MinAnySettlementSpacing;
    }

    /// <summary>
    /// Determines if a settlement can be placed at the given elevation.
    /// </summary>
    /// <param name="elevation">Elevation of proposed settlement location.</param>
    /// <returns>True if elevation is suitable for settlement.</returns>
    public static bool IsElevationSuitable(CanonicalLength elevation)
    {
        return elevation >= MinSettlementElevation && elevation <= MaxSettlementElevation;
    }

    /// <summary>
    /// Determines if a settlement has sufficient area for its population.
    /// </summary>
    /// <param name="area">Settlement area.</param>
    /// <param name="population">Settlement population.</param>
    /// <returns>True if area is sufficient.</returns>
    public static bool HasSufficientArea(CanonicalArea area, int population)
    {
        var requiredArea = new CanonicalArea(MinAgriculturalAreaPerPerson.Value * population);
        return area >= requiredArea;
    }

    /// <summary>
    /// Gets the minimum area required for a settlement type.
    /// </summary>
    /// <param name="settlementType">Type of settlement.</param>
    /// <returns>Minimum area required.</returns>
    public static CanonicalArea GetMinimumArea(SettlementType settlementType)
    {
        return settlementType switch
        {
            SettlementType.Village => MinVillageArea,
            SettlementType.Town => MinTownArea,
            SettlementType.City => MinCityArea,
            SettlementType.Metropolis => MinCityArea * 5, // 5x city area
            _ => MinVillageArea
        };
    }

    /// <summary>
    /// Determines if a settlement type is considered "major".
    /// </summary>
    /// <param name="settlementType">Type of settlement.</param>
    /// <returns>True if major settlement.</returns>
    private static bool IsMajorSettlement(SettlementType settlementType)
    {
        return settlementType is SettlementType.Town or SettlementType.City or SettlementType.Metropolis;
    }
}

/// <summary>
/// Types of settlements in the simulation.
/// </summary>
public enum SettlementType
{
    /// <summary>
    /// Small rural settlement, typically under 1000 people.
    /// </summary>
    Village,

    /// <summary>
    /// Medium-sized settlement, 1000-10000 people.
    /// </summary>
    Town,

    /// <summary>
    /// Large urban center, 10000-100000 people.
    /// </summary>
    City,

    /// <summary>
    /// Very large urban center, over 100000 people.
    /// </summary>
    Metropolis
}
