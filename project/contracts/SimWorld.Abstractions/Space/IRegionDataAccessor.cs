using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Climate;
using SimWorld.Abstractions.Culture;
using SimWorld.Abstractions.Geology;
using SimWorld.Abstractions.Hydrology;
using SimWorld.Abstractions.Political;
using SimWorld.Abstractions.Settlement;

namespace SimWorld.Abstractions.Space;

/// <summary>
/// Interface for accessing region data across different domain layers.
/// </summary>
public interface IRegionDataAccessor
{
    /// <summary>
    /// Gets geology data for a region.
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The geology region data.</returns>
    Task<GeologyRegionData?> GetGeologyDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets climate data for a region.
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of climate zones for the region.</returns>
    Task<List<ClimateZone>> GetClimateDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets culture data for a region.
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of cultures present in the region.</returns>
    Task<List<Culture.Culture>> GetCultureDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets political data for a region.
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of states controlling the region.</returns>
    Task<List<State>> GetPoliticalDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets settlement data for a region.
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of settlements in the region.</returns>
    Task<List<Settlement.Settlement>> GetSettlementDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets hydrology data for a region.
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of river segments affecting the region.</returns>
    Task<List<RiverSegment>> GetHydrologyDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all data for a region across all layers.
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Complete region data across all layers.</returns>
    Task<RegionCompleteData> GetCompleteRegionDataAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Complete data for a region across all domain layers.
/// </summary>
public record RegionCompleteData
{
    /// <summary>
    /// The base region entity.
    /// </summary>
    public required Region Region { get; init; }

    /// <summary>
    /// Geology data for the region.
    /// </summary>
    public GeologyRegionData? Geology { get; init; }

    /// <summary>
    /// Climate data for the region.
    /// </summary>
    public List<ClimateZone> Climate { get; init; } = new();

    /// <summary>
    /// Culture data for the region.
    /// </summary>
    public List<Culture.Culture> Cultures { get; init; } = new();

    /// <summary>
    /// Political data for the region.
    /// </summary>
    public List<State> States { get; init; } = new();

    /// <summary>
    /// Settlement data for the region.
    /// </summary>
    public List<Settlement.Settlement> Settlements { get; init; } = new();

    /// <summary>
    /// Hydrology data for the region.
    /// </summary>
    public List<RiverSegment> Rivers { get; init; } = new();
}
