using SimWorld.Abstractions;
using SimWorld.Abstractions.Hydrology;
using SimWorld.Hydrology.Services;

namespace SimWorld.Hydrology.Services;

public sealed class Service : IService
{
    private readonly IHydrologyRepository _hydrologyRepository;

    public Service(IHydrologyRepository hydrologyRepository)
    {
        _hydrologyRepository = hydrologyRepository ?? throw new ArgumentNullException(nameof(hydrologyRepository));
    }

    public async Task<RiverSegment?> GetRiverSegmentByIdAsync(string segmentId, CancellationToken ct = default)
    {
        return await _hydrologyRepository.GetRiverSegmentById(segmentId, ct);
    }

    public async IAsyncEnumerable<RiverSegment> GetRiverSegmentsByRiverAsync(
        string riverId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var segments = await _hydrologyRepository.GetRiverSegmentsByRiverId(riverId, ct);
        foreach (var segment in segments)
        {
            ct.ThrowIfCancellationRequested();
            yield return segment;
        }
    }

    public async IAsyncEnumerable<RiverSegment> GetRiverSegmentsByWorldAsync(
        string worldId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        // TODO: Implement world-level query - requires extending IHydrologyRepository
        await Task.CompletedTask;
        yield break;
    }

    public async IAsyncEnumerable<RiverSegment> GetRiverSegmentsByRegionAsync(
        string regionId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        // TODO: Implement region-level query - requires extending IHydrologyRepository
        await Task.CompletedTask;
        yield break;
    }

    public Task<IReadOnlyList<string>> GetRiverIdsInWorldAsync(string worldId, CancellationToken ct = default)
    {
        // TODO: Implement - requires extending IHydrologyRepository
        return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    }

    public async Task<double> GetTotalRiverVolumeAsync(string riverId, CancellationToken ct = default)
    {
        var segments = await _hydrologyRepository.GetRiverSegmentsByRiverId(riverId, ct);
        return segments.Sum(s => s.Volume);
    }

    public async Task<double> GetAverageSedimentLoadAsync(string riverId, CancellationToken ct = default)
    {
        var segments = await _hydrologyRepository.GetRiverSegmentsByRiverId(riverId, ct);
        var segmentList = segments.ToList();
        if (segmentList.Count == 0) return 0.0;
        return segmentList.Average(s => s.SedimentLoad);
    }

    public Task<IReadOnlyList<string>> GetRegionsWithRiversAsync(string worldId, CancellationToken ct = default)
    {
        // TODO: Implement - requires extending IHydrologyRepository
        return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    }

    public Task<IReadOnlyList<string>> GetRiversByMinVolumeAsync(
        string worldId,
        double minVolume,
        CancellationToken ct = default)
    {
        // TODO: Implement - requires extending IHydrologyRepository
        return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    }

    public async Task<RiverSegment> CreateRiverSegmentAsync(
        string riverId,
        string sourceRegionId,
        string targetRegionId,
        int voronoiEdgeId,
        float volume,
        float sedimentLoad,
        CancellationToken ct = default)
    {
        var segment = new RiverSegment
        {
            Id = $"river_seg_{Guid.NewGuid():N}",
            RiverId = riverId,
            SourceRegionId = sourceRegionId,
            TargetRegionId = targetRegionId,
            VoronoiEdgeId = voronoiEdgeId,
            Volume = volume,
            SedimentLoad = sedimentLoad
        };

        await _hydrologyRepository.SaveRiverSegment(segment, ct);
        return segment;
    }

    public async Task<RiverSegment> UpdateRiverSegmentFlowAsync(
        string segmentId,
        float newVolume,
        float newSedimentLoad,
        CancellationToken ct = default)
    {
        var existing = await _hydrologyRepository.GetRiverSegmentById(segmentId, ct);
        if (existing == null)
        {
            throw new InvalidOperationException($"River segment '{segmentId}' not found.");
        }

        var updated = existing with
        {
            Volume = newVolume,
            SedimentLoad = newSedimentLoad
        };

        await _hydrologyRepository.SaveRiverSegment(updated, ct);
        return updated;
    }

    public Task SimulateHydrologyStepAsync(
        string worldId,
        long deltaTicks,
        CancellationToken ct = default)
    {
        // TODO: Implement hydrology simulation step
        return Task.CompletedTask;
    }

    public Task<int> CountRiverSegmentsAsync(string worldId, CancellationToken ct = default)
    {
        // TODO: Implement - requires extending IHydrologyRepository
        return Task.FromResult(0);
    }

    public Task<int> CountRiversAsync(string worldId, CancellationToken ct = default)
    {
        // TODO: Implement - requires extending IHydrologyRepository
        return Task.FromResult(0);
    }
}
