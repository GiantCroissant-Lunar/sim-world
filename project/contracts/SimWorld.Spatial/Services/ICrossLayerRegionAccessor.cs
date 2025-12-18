namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Cross-layer accessor for querying region data across all domain layers.
/// See RFC-008 §5 for cross-layer alignment specification.
/// </summary>
public interface ICrossLayerRegionAccessor
{
    /// <summary>
    /// Gets all layer data for a region in a single query.
    /// </summary>
    /// <param name="regionId">The region identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Composite region data across all layers.</returns>
    Task<CrossLayerRegionData?> GetAllLayerDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets geology data for a region.
    /// </summary>
    Task<GeologyLayerData?> GetGeologyDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets climate data for a region.
    /// </summary>
    Task<ClimateLayerData?> GetClimateDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets political data for a region.
    /// </summary>
    Task<PoliticalLayerData?> GetPoliticalDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets biome data for a region.
    /// </summary>
    Task<BiomeLayerData?> GetBiomeDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets hydrology data for a region.
    /// </summary>
    Task<HydrologyLayerData?> GetHydrologyDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates geology data for a region.
    /// </summary>
    Task SetGeologyDataAsync(
        GeologyLayerData data,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates climate data for a region.
    /// </summary>
    Task SetClimateDataAsync(
        ClimateLayerData data,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates political data for a region.
    /// </summary>
    Task SetPoliticalDataAsync(
        PoliticalLayerData data,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates biome data for a region.
    /// </summary>
    Task SetBiomeDataAsync(
        BiomeLayerData data,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates hydrology data for a region.
    /// </summary>
    Task SetHydrologyDataAsync(
        HydrologyLayerData data,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries regions by layer-specific criteria.
    /// </summary>
    /// <param name="query">The query parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Regions matching the query.</returns>
    Task<IReadOnlyList<RegionId>> QueryRegionsAsync(
        RegionLayerQuery query,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Composite data for a region across all layers.
/// See RFC-008 §5.1 for the multi-attribute region concept.
/// </summary>
public sealed record CrossLayerRegionData
{
    /// <summary>
    /// The base region entity.
    /// </summary>
    public required Region Region { get; init; }

    /// <summary>
    /// Geology layer data (elevation, rock type, etc.).
    /// </summary>
    public GeologyLayerData? Geology { get; init; }

    /// <summary>
    /// Climate layer data (temperature, rainfall, etc.).
    /// </summary>
    public ClimateLayerData? Climate { get; init; }

    /// <summary>
    /// Political layer data (state, culture, population).
    /// </summary>
    public PoliticalLayerData? Political { get; init; }

    /// <summary>
    /// Biome layer data (vegetation, biodiversity).
    /// </summary>
    public BiomeLayerData? Biome { get; init; }

    /// <summary>
    /// Hydrology layer data (rivers, lakes, watersheds).
    /// </summary>
    public HydrologyLayerData? Hydrology { get; init; }
}

/// <summary>
/// Query parameters for cross-layer region searches.
/// </summary>
public sealed record RegionLayerQuery
{
    /// <summary>
    /// Filter by hierarchy level.
    /// </summary>
    public int? Level { get; init; }

    /// <summary>
    /// Filter by region type.
    /// </summary>
    public RegionType? RegionType { get; init; }

    /// <summary>
    /// Filter by minimum elevation.
    /// </summary>
    public float? MinElevation { get; init; }

    /// <summary>
    /// Filter by maximum elevation.
    /// </summary>
    public float? MaxElevation { get; init; }

    /// <summary>
    /// Filter by Köppen classification.
    /// </summary>
    public string? KoppenClassification { get; init; }

    /// <summary>
    /// Filter by biome type.
    /// </summary>
    public string? BiomeType { get; init; }

    /// <summary>
    /// Filter by state ID.
    /// </summary>
    public string? StateId { get; init; }

    /// <summary>
    /// Filter by culture ID.
    /// </summary>
    public string? CultureId { get; init; }

    /// <summary>
    /// Filter by minimum population.
    /// </summary>
    public int? MinPopulation { get; init; }

    /// <summary>
    /// Filter regions within this extent.
    /// </summary>
    public CanonicalExtent? WithinExtent { get; init; }

    /// <summary>
    /// Maximum number of results to return.
    /// </summary>
    public int? Limit { get; init; }
}
