using SimWorld.Hydrology.Abstractions;

namespace SimWorld.Hydrology.Services;

[global::Plate.SCG.Resilience.Decorator.Attributes.Resilient("simworld.hydrology.service")]
public interface IService
{
    Task<RiverSegment?> GetRiverSegmentByIdAsync(string segmentId, CancellationToken ct = default);

    IAsyncEnumerable<RiverSegment> GetRiverSegmentsByRiverAsync(string riverId, CancellationToken ct = default);

    IAsyncEnumerable<RiverSegment> GetRiverSegmentsByWorldAsync(string worldId, CancellationToken ct = default);

    IAsyncEnumerable<RiverSegment> GetRiverSegmentsByRegionAsync(string regionId, CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetRiverIdsInWorldAsync(string worldId, CancellationToken ct = default);

    Task<double> GetTotalRiverVolumeAsync(string riverId, CancellationToken ct = default);

    Task<double> GetAverageSedimentLoadAsync(string riverId, CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetRegionsWithRiversAsync(string worldId, CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetRiversByMinVolumeAsync(
        string worldId,
        double minVolume,
        CancellationToken ct = default);

    Task<RiverSegment> CreateRiverSegmentAsync(
        string riverId,
        string sourceRegionId,
        string targetRegionId,
        int voronoiEdgeId,
        float volume,
        float sedimentLoad,
        CancellationToken ct = default);

    Task<RiverSegment> UpdateRiverSegmentFlowAsync(
        string segmentId,
        float newVolume,
        float newSedimentLoad,
        CancellationToken ct = default);

    Task SimulateHydrologyStepAsync(
        string worldId,
        long deltaTicks,
        CancellationToken ct = default);

    Task<int> CountRiverSegmentsAsync(string worldId, CancellationToken ct = default);

    Task<int> CountRiversAsync(string worldId, CancellationToken ct = default);
}
