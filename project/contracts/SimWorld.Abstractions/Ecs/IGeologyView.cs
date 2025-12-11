namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Geology summary view, read by physical, eco, and socio-cultural worlds.
/// Built by GeologyProjector from RFC-005 geology events.
/// </summary>
/// <remarks>
/// Per RFC-012 §5.3, shared read models provide cross-world access to
/// slowly-evolving domain layers such as geology. This view exposes
/// terrain source configuration and aggregated uplift/erosion metrics
/// at the regional level.
/// </remarks>
public interface IGeologyView
{
    /// <summary>
    /// Gets geology data for a region at a specific tick.
    /// </summary>
    /// <param name="regionId">The region identifier.</param>
    /// <param name="tick">The global tick to query.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Geology data for the region, or null if no data is available.</returns>
    Task<GeologyRegionState?> GetGeologyForRegionAsync(
        string regionId,
        long tick,
        CancellationToken ct = default);

    /// <summary>
    /// Gets regions whose cumulative uplift exceeds the specified threshold
    /// at or before the specified tick.
    /// </summary>
    /// <param name="tick">The global tick to query.</param>
    /// <param name="minCumulativeUplift">Minimum cumulative uplift in canonical length units (CLU).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of region identifiers with significant uplift.</returns>
    Task<IReadOnlyList<string>> GetRegionsWithSignificantUpliftAsync(
        long tick,
        double minCumulativeUplift,
        CancellationToken ct = default);
}

/// <summary>
/// Geology data for a region at a point in time.
/// </summary>
/// <param name="RegionId">Region identifier.</param>
/// <param name="Tick">Global tick of this data.</param>
/// <param name="TerrainSourceKind">Current terrain source kind (e.g., ProceduralTectonics, ExternalHeightfield).</param>
/// <param name="ExternalSourceId">External dataset identifier, if applicable.</param>
/// <param name="ExternalSourceVersion">Version or timestamp of the external dataset.</param>
/// <param name="ExternalImportMode">Import mode for external heightfield (e.g., Fixed or Seeded).</param>
/// <param name="ResolutionMeters">Nominal grid resolution in meters.</param>
/// <param name="Checksum">Checksum of the heightfield data, if known.</param>
/// <param name="CumulativeUplift">Cumulative uplift in canonical length units (CLU).</param>
/// <param name="CumulativeDeltaGrowth">Cumulative river delta growth in CLU.</param>
/// <param name="LastUpliftTick">Tick of the latest uplift event affecting this region.</param>
/// <param name="LastErosionEpochTick">Tick of the latest erosion epoch summary affecting this region.</param>
public record GeologyRegionState(
    string RegionId,
    long Tick,
    string? TerrainSourceKind,
    string? ExternalSourceId,
    string? ExternalSourceVersion,
    string? ExternalImportMode,
    double? ResolutionMeters,
    string? Checksum,
    double CumulativeUplift,
    double CumulativeDeltaGrowth,
    long? LastUpliftTick,
    long? LastErosionEpochTick);
