namespace SimWorld.Climate.Services;

[global::Plate.SCG.Resilience.Decorator.Attributes.Resilient("simworld.climate.service")]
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
