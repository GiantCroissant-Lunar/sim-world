namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Hydrology summary view, read by physical, eco, and socio-cultural worlds.
/// Built by HydrologyProjector from RFC-005 hydrology events.
/// </summary>
/// <remarks>
/// Per RFC-012 §5.3, shared read models provide cross-world access to
/// slowly-evolving domain layers such as hydrology. This view exposes
/// flood history and related hydrological metrics at the regional level.
/// </remarks>
public interface IHydrologyView
{
    /// <summary>
    /// Gets hydrology data for a region at a specific tick.
    /// </summary>
    /// <param name="regionId">The region identifier.</param>
    /// <param name="tick">The global tick to query.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Hydrology data for the region, or null if no data is available.</returns>
    Task<HydrologyRegionState?> GetHydrologyForRegionAsync(
        string regionId,
        long tick,
        CancellationToken ct = default);

    /// <summary>
    /// Gets regions whose most recent megaflood peak discharge exceeds the
    /// specified threshold at or before the specified tick.
    /// </summary>
    /// <param name="tick">The global tick to query.</param>
    /// <param name="minPeakDischarge">Minimum peak discharge in cubic meters per second (m³/s).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of region identifiers with significant flooding.</returns>
    Task<IReadOnlyList<string>> GetRegionsWithSignificantFloodingAsync(
        long tick,
        double minPeakDischarge,
        CancellationToken ct = default);

    /// <summary>
    /// Gets regions that have experienced at least the specified number of
    /// megaflood events at or before the specified tick.
    /// </summary>
    /// <param name="tick">The global tick to query.</param>
    /// <param name="minMegaFloodCount">
    /// Minimum number of megaflood events that must have affected a region.
    /// </param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of region identifiers with frequent megaflooding.</returns>
    Task<IReadOnlyList<string>> GetRegionsWithFrequentMegaFloodingAsync(
        long tick,
        int minMegaFloodCount,
        CancellationToken ct = default);
}

/// <summary>
/// Hydrology data for a region at a point in time.
/// </summary>
/// <param name="RegionId">Region identifier.</param>
/// <param name="Tick">Global tick of this data.</param>
/// <param name="LastMegaFloodPeakDischarge">
/// Peak discharge of the most recent megaflood affecting this region,
/// in cubic meters per second (m³/s).
/// </param>
/// <param name="MaxMegaFloodPeakDischarge">
/// Maximum peak discharge observed across all recorded megafloods
/// affecting this region, in cubic meters per second (m³/s).
/// </param>
/// <param name="MegaFloodCount">
/// Total number of megaflood events that have affected this region
/// up to and including this tick.
/// </param>
/// <param name="LastMegaFloodSource">
/// Source/cause of the most recent megaflood (e.g., GlacialLakeBurst, IceDamFailure).
/// </param>
/// <param name="LastMegaFloodErosionImpact">
/// Erosion impact classification of the most recent megaflood
/// (e.g., CanyonFormation, ScablandCreation).
/// </param>
/// <param name="LastMegaFloodTick">Tick of the most recent megaflood affecting this region.</param>
public record HydrologyRegionState(
    string RegionId,
    long Tick,
    double? LastMegaFloodPeakDischarge,
    double? MaxMegaFloodPeakDischarge,
    int MegaFloodCount,
    string? LastMegaFloodSource,
    string? LastMegaFloodErosionImpact,
    long? LastMegaFloodTick);
