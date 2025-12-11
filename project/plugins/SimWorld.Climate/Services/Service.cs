using SimWorld.Climate.Services;

namespace SimWorld.Climate.Services;

public sealed class Service : IService
{
    private readonly SimWorld.Abstractions.Ecs.IClimateView _climateView;

    public Service(SimWorld.Abstractions.Ecs.IClimateView climateView)
    {
        _climateView = climateView ?? throw new ArgumentNullException(nameof(climateView));
    }

    public Task<SimWorld.Abstractions.Ecs.ClimateData?> GetClimateForRegionAsync(
        string regionId,
        long tick,
        CancellationToken ct = default)
    {
        return _climateView.GetClimateForRegionAsync(regionId, tick, ct);
    }

    public Task<IReadOnlyList<string>> GetRegionsInDroughtAsync(
        long tick,
        CancellationToken ct = default)
    {
        return _climateView.GetRegionsInDroughtAsync(tick, ct);
    }

    public Task<IReadOnlyList<string>> GetRegionsWithExtremeTempsAsync(
        long tick,
        double? minTemp,
        double? maxTemp,
        CancellationToken ct = default)
    {
        return _climateView.GetRegionsWithExtremeTempsAsync(tick, minTemp, maxTemp, ct);
    }
}
