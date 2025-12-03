namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Climate summary view, read by Eco and Socio-Cultural worlds.
/// Built by ClimateProjector from climate events.
/// </summary>
/// <remarks>
/// Per RFC-012 §5.3, shared read models provide climate data needed by multiple worlds.
/// The Eco world uses this to determine habitat suitability.
/// The Socio-Cultural world uses this to detect droughts and resource stress.
/// </remarks>
public interface IClimateView
{
    /// <summary>
    /// Gets climate data for a region at a specific tick.
    /// </summary>
    /// <param name="regionId">The region identifier.</param>
    /// <param name="tick">The global tick to query.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Climate data for the region.</returns>
    Task<ClimateData?> GetClimateForRegionAsync(string regionId, long tick, CancellationToken ct = default);

    /// <summary>
    /// Gets regions currently in drought at a specific tick.
    /// </summary>
    /// <param name="tick">The global tick to query.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of region identifiers in drought.</returns>
    Task<IReadOnlyList<string>> GetRegionsInDroughtAsync(long tick, CancellationToken ct = default);

    /// <summary>
    /// Gets regions with extreme temperatures at a specific tick.
    /// </summary>
    /// <param name="tick">The global tick to query.</param>
    /// <param name="minTemp">Minimum temperature threshold.</param>
    /// <param name="maxTemp">Maximum temperature threshold.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of region identifiers with extreme temperatures.</returns>
    Task<IReadOnlyList<string>> GetRegionsWithExtremeTempsAsync(
        long tick,
        double? minTemp,
        double? maxTemp,
        CancellationToken ct = default);
}

/// <summary>
/// Climate data for a region at a point in time.
/// </summary>
/// <param name="RegionId">Region identifier.</param>
/// <param name="Tick">Global tick of this data.</param>
/// <param name="Temperature">Average temperature in Celsius.</param>
/// <param name="Moisture">Moisture level (0-1).</param>
/// <param name="Precipitation">Annual precipitation in mm.</param>
/// <param name="IsDrought">Whether the region is in drought.</param>
/// <param name="KoppenClass">Köppen climate classification.</param>
public record ClimateData(
    string RegionId,
    long Tick,
    double Temperature,
    double Moisture,
    double Precipitation,
    bool IsDrought,
    string? KoppenClass);
