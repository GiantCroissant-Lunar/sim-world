using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Hydrology.Abstractions;

namespace SimWorld.Hydrology.Services;

public partial class ProxyService : IService
{
    private IService Inner => _registry.Get<IService>();

    public Task<RiverSegment?> GetRiverSegmentByIdAsync(string segmentId, CancellationToken ct = default) =>
        Inner.GetRiverSegmentByIdAsync(segmentId, ct);

    public IAsyncEnumerable<RiverSegment> GetRiverSegmentsByRiverAsync(string riverId, CancellationToken ct = default) =>
        Inner.GetRiverSegmentsByRiverAsync(riverId, ct);

    public IAsyncEnumerable<RiverSegment> GetRiverSegmentsByWorldAsync(string worldId, CancellationToken ct = default) =>
        Inner.GetRiverSegmentsByWorldAsync(worldId, ct);

    public IAsyncEnumerable<RiverSegment> GetRiverSegmentsByRegionAsync(string regionId, CancellationToken ct = default) =>
        Inner.GetRiverSegmentsByRegionAsync(regionId, ct);

    public Task<IReadOnlyList<string>> GetRiverIdsInWorldAsync(string worldId, CancellationToken ct = default) =>
        Inner.GetRiverIdsInWorldAsync(worldId, ct);

    public Task<double> GetTotalRiverVolumeAsync(string riverId, CancellationToken ct = default) =>
        Inner.GetTotalRiverVolumeAsync(riverId, ct);

    public Task<double> GetAverageSedimentLoadAsync(string riverId, CancellationToken ct = default) =>
        Inner.GetAverageSedimentLoadAsync(riverId, ct);

    public Task<IReadOnlyList<string>> GetRegionsWithRiversAsync(string worldId, CancellationToken ct = default) =>
        Inner.GetRegionsWithRiversAsync(worldId, ct);

    public Task<IReadOnlyList<string>> GetRiversByMinVolumeAsync(
        string worldId,
        double minVolume,
        CancellationToken ct = default) =>
        Inner.GetRiversByMinVolumeAsync(worldId, minVolume, ct);

    public Task<RiverSegment> CreateRiverSegmentAsync(
        string riverId,
        string sourceRegionId,
        string targetRegionId,
        int voronoiEdgeId,
        float volume,
        float sedimentLoad,
        CancellationToken ct = default) =>
        Inner.CreateRiverSegmentAsync(riverId, sourceRegionId, targetRegionId, voronoiEdgeId, volume, sedimentLoad, ct);

    public Task<RiverSegment> UpdateRiverSegmentFlowAsync(
        string segmentId,
        float newVolume,
        float newSedimentLoad,
        CancellationToken ct = default) =>
        Inner.UpdateRiverSegmentFlowAsync(segmentId, newVolume, newSedimentLoad, ct);

    public Task SimulateHydrologyStepAsync(
        string worldId,
        long deltaTicks,
        CancellationToken ct = default) =>
        Inner.SimulateHydrologyStepAsync(worldId, deltaTicks, ct);

    public Task<int> CountRiverSegmentsAsync(string worldId, CancellationToken ct = default) =>
        Inner.CountRiverSegmentsAsync(worldId, ct);

    public Task<int> CountRiversAsync(string worldId, CancellationToken ct = default) =>
        Inner.CountRiversAsync(worldId, ct);
}
