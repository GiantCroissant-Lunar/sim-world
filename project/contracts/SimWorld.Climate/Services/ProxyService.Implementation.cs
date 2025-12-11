using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Climate.Services;

public partial class ProxyService : IService
{
    private IService Inner => _registry.Get<IService>();

    public Task<SimWorld.Abstractions.Ecs.ClimateData?> GetClimateForRegionAsync(
        string regionId,
        long tick,
        CancellationToken ct = default)
    {
        // Runtime resolution of the concrete climate service will be wired up via PluginArchi.
        // For now, this stub throws if invoked.
        return Inner.GetClimateForRegionAsync(regionId, tick, ct);
    }

    public Task<IReadOnlyList<string>> GetRegionsInDroughtAsync(
        long tick,
        CancellationToken ct = default)
    {
        return Inner.GetRegionsInDroughtAsync(tick, ct);
    }

    public Task<IReadOnlyList<string>> GetRegionsWithExtremeTempsAsync(
        long tick,
        double? minTemp,
        double? maxTemp,
        CancellationToken ct = default)
    {
        return Inner.GetRegionsWithExtremeTempsAsync(tick, minTemp, maxTemp, ct);
    }
}
