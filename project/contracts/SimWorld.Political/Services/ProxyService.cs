using PluginArchi.Contracts;
using PluginArchi.Contracts.Attributes;

namespace SimWorld.Political.Services;

[RealizeService(typeof(IService))]
public partial class ProxyService
{
    private readonly IRegistry _registry;

    public ProxyService(IRegistry registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }
}
