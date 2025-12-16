using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Abstractions.Ecs;

public interface IWorldTickScalePolicyProvider
{
    WorldTickScalePolicy GetPolicy();

    void ApplyPolicy(WorldTickScalePolicy policy);

    bool TryGetTickScale(string domainName, out TickScale scale);

    void SetTickScale(string domainName, TickScale scale);
}
