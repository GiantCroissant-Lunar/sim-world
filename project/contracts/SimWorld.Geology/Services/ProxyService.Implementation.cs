using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Geology.Abstractions;
using GeologyPlate = SimWorld.Geology.Abstractions.Plate;

namespace SimWorld.Geology.Services;

public partial class ProxyService : IService
{
    private IService Inner => _registry.Get<IService>();

    public Task<GeologyPlate?> GetPlateByIdAsync(string plateId, CancellationToken ct = default) =>
        Inner.GetPlateByIdAsync(plateId, ct);

    public IAsyncEnumerable<GeologyPlate> GetPlatesByWorldAsync(string worldId, CancellationToken ct = default) =>
        Inner.GetPlatesByWorldAsync(worldId, ct);

    public Task<GeologyRegionData?> GetRegionDataAsync(string regionId, CancellationToken ct = default) =>
        Inner.GetRegionDataAsync(regionId, ct);

    public Task<IReadOnlyList<GeologyRegionData>> GetRegionDataByWorldAsync(
        string worldId,
        CancellationToken ct = default) =>
        Inner.GetRegionDataByWorldAsync(worldId, ct);

    public Task<double> GetElevationAtPointAsync(
        string worldId,
        double latitude,
        double longitude,
        long tick,
        CancellationToken ct = default) =>
        Inner.GetElevationAtPointAsync(worldId, latitude, longitude, tick, ct);

    public Task<IReadOnlyList<string>> GetRegionsAboveElevationAsync(
        string worldId,
        double minElevation,
        CancellationToken ct = default) =>
        Inner.GetRegionsAboveElevationAsync(worldId, minElevation, ct);

    public Task<IReadOnlyList<string>> GetRegionsBelowElevationAsync(
        string worldId,
        double maxElevation,
        CancellationToken ct = default) =>
        Inner.GetRegionsBelowElevationAsync(worldId, maxElevation, ct);

    public Task<GeologyPlate> CreatePlateAsync(
        string worldId,
        double centerLat,
        double centerLon,
        double velocityX,
        double velocityY,
        float density,
        double elevationBase,
        IEnumerable<string> boundaryIds,
        CancellationToken ct = default) =>
        Inner.CreatePlateAsync(worldId, centerLat, centerLon, velocityX, velocityY, density, elevationBase, boundaryIds, ct);

    public Task<GeologyRegionData> AssignRegionToPlateAsync(
        string regionId,
        string plateId,
        IEnumerable<int> voronoiCellIds,
        CancellationToken ct = default) =>
        Inner.AssignRegionToPlateAsync(regionId, plateId, voronoiCellIds, ct);

    public Task SimulateGeologyStepAsync(
        string worldId,
        long deltaTicks,
        CancellationToken ct = default) =>
        Inner.SimulateGeologyStepAsync(worldId, deltaTicks, ct);

    public Task<int> CountPlatesAsync(string worldId, CancellationToken ct = default) =>
        Inner.CountPlatesAsync(worldId, ct);
}
