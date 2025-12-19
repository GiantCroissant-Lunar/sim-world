using SimWorld.Abstractions;
using SimWorld.Geology.Abstractions;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Geology.Services;

using GeologyPlate = SimWorld.Geology.Abstractions.Plate;

namespace SimWorld.Geology.Services;

public sealed class Service : IService
{
    private readonly IGeologyRepository _geologyRepository;
    private readonly IGeologySystem _geologySystem;

    public Service(IGeologyRepository geologyRepository, IGeologySystem geologySystem)
    {
        _geologyRepository = geologyRepository ?? throw new ArgumentNullException(nameof(geologyRepository));
        _geologySystem = geologySystem ?? throw new ArgumentNullException(nameof(geologySystem));
    }

    public async Task<GeologyPlate?> GetPlateByIdAsync(string plateId, CancellationToken ct = default)
    {
        return await _geologyRepository.GetPlateById(plateId, ct);
    }

    public async IAsyncEnumerable<GeologyPlate> GetPlatesByWorldAsync(string worldId, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var plates = await _geologyRepository.GetPlatesByWorldId(worldId, ct);
        foreach (var plate in plates)
        {
            ct.ThrowIfCancellationRequested();
            yield return plate;
        }
    }

    public async Task<GeologyRegionData?> GetRegionDataAsync(string regionId, CancellationToken ct = default)
    {
        return await _geologyRepository.GetRegionData(regionId, ct);
    }

    public async Task<IReadOnlyList<GeologyRegionData>> GetRegionDataByWorldAsync(
        string worldId,
        CancellationToken ct = default)
    {
        var plates = await _geologyRepository.GetPlatesByWorldId(worldId, ct);
        var regionDataList = new List<GeologyRegionData>();

        foreach (var plate in plates)
        {
            ct.ThrowIfCancellationRequested();
            foreach (var boundaryId in plate.BoundaryIds)
            {
                var regionData = await _geologyRepository.GetRegionData(boundaryId, ct);
                if (regionData != null)
                {
                    regionDataList.Add(regionData);
                }
            }
        }

        return regionDataList;
    }

    public Task<double> GetElevationAtPointAsync(
        string worldId,
        double latitude,
        double longitude,
        long tick,
        CancellationToken ct = default)
    {
        // TODO: Implement elevation lookup from heightfield service
        return Task.FromResult(0.0);
    }

    public Task<IReadOnlyList<string>> GetRegionsAboveElevationAsync(
        string worldId,
        double minElevation,
        CancellationToken ct = default)
    {
        // TODO: Implement region query by elevation
        return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    }

    public Task<IReadOnlyList<string>> GetRegionsBelowElevationAsync(
        string worldId,
        double maxElevation,
        CancellationToken ct = default)
    {
        // TODO: Implement region query by elevation
        return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    }

    public async Task<GeologyPlate> CreatePlateAsync(
        string worldId,
        double centerLat,
        double centerLon,
        double velocityX,
        double velocityY,
        float density,
        double elevationBase,
        IEnumerable<string> boundaryIds,
        CancellationToken ct = default)
    {
        var plate = new GeologyPlate
        {
            Id = $"plate_{Guid.NewGuid():N}",
            WorldId = worldId,
            Center = new Point2D<CanonicalLength>(
                new CanonicalLength(centerLat),
                new CanonicalLength(centerLon)),
            Velocity = new Point2D<CanonicalLength>(
                new CanonicalLength(velocityX),
                new CanonicalLength(velocityY)),
            Density = density,
            ElevationBase = new CanonicalLength(elevationBase),
            FormedTick = new CanonicalTick(0), // TODO: Get current tick from time service
            BoundaryIds = boundaryIds.ToList()
        };

        await _geologyRepository.SavePlate(plate, ct);
        return plate;
    }

    public async Task<GeologyRegionData> AssignRegionToPlateAsync(
        string regionId,
        string plateId,
        IEnumerable<int> voronoiCellIds,
        CancellationToken ct = default)
    {
        var regionData = new GeologyRegionData
        {
            RegionId = regionId,
            VoronoiCellIds = voronoiCellIds.ToList(),
            VersionTick = new CanonicalTick(0) // TODO: Get current tick from time service
        };

        await _geologyRepository.SaveRegionData(regionData, ct);
        return regionData;
    }

    public async Task SimulateGeologyStepAsync(
        string worldId,
        long deltaTicks,
        CancellationToken ct = default)
    {
        // TODO: Get world from repository and call geology system
        // var world = await _worldRepository.GetAsync(worldId, ct);
        // if (world != null)
        // {
        //     await _geologySystem.UpdateAsync(world, deltaTicks);
        // }
        await Task.CompletedTask;
    }

    public async Task<int> CountPlatesAsync(string worldId, CancellationToken ct = default)
    {
        var plates = await _geologyRepository.GetPlatesByWorldId(worldId, ct);
        return plates.Count();
    }
}
