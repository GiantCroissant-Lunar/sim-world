using SimWorld.Geology.Abstractions;

namespace SimWorld.Geology.Services;

public interface IService
{
    Task<Plate?> GetPlateByIdAsync(string plateId, CancellationToken ct = default);

    IAsyncEnumerable<Plate> GetPlatesByWorldAsync(string worldId, CancellationToken ct = default);

    Task<GeologyRegionData?> GetRegionDataAsync(string regionId, CancellationToken ct = default);

    Task<IReadOnlyList<GeologyRegionData>> GetRegionDataByWorldAsync(
        string worldId,
        CancellationToken ct = default);

    Task<double> GetElevationAtPointAsync(
        string worldId,
        double latitude,
        double longitude,
        long tick,
        CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetRegionsAboveElevationAsync(
        string worldId,
        double minElevation,
        CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetRegionsBelowElevationAsync(
        string worldId,
        double maxElevation,
        CancellationToken ct = default);

    Task<Plate> CreatePlateAsync(
        string worldId,
        double centerLat,
        double centerLon,
        double velocityX,
        double velocityY,
        float density,
        double elevationBase,
        IEnumerable<string> boundaryIds,
        CancellationToken ct = default);

    Task<GeologyRegionData> AssignRegionToPlateAsync(
        string regionId,
        string plateId,
        IEnumerable<int> voronoiCellIds,
        CancellationToken ct = default);

    Task SimulateGeologyStepAsync(
        string worldId,
        long deltaTicks,
        CancellationToken ct = default);

    Task<int> CountPlatesAsync(string worldId, CancellationToken ct = default);
}
