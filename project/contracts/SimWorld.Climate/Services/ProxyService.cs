using PluginArchi.Contracts;
using PluginArchi.Contracts.Attributes;

namespace SimWorld.Climate.Services;

[RealizeService(typeof(IService))]
public partial class ProxyService
{
    private readonly IRegistry _registry;

    public ProxyService(IRegistry registry)
    {
        _registry = registry ?? throw new System.ArgumentNullException(nameof(registry));
    }
}
