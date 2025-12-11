namespace SimWorld.Climate.Services;

public interface IService
{
    Task<SimWorld.Abstractions.Ecs.ClimateData?> GetClimateForRegionAsync(
        string regionId,
        long tick,
        CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetRegionsInDroughtAsync(
        long tick,
        CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetRegionsWithExtremeTempsAsync(
        long tick,
        double? minTemp,
        double? maxTemp,
        CancellationToken ct = default);
}
