using Microsoft.Extensions.DependencyInjection;
using PluginArchi.Contracts;

namespace SimWorld.Climate.Services.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddServicesServiceProxy(
        this IServiceCollection services,
        SelectionMode mode = SelectionMode.HighestPriority)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<SimWorld.Climate.Services.IService>(sp =>
        {
            var registry = sp.GetRequiredService<IRegistry>();
            return new SimWorld.Climate.Services.ProxyService(registry);
        });

        return services;
    }
}
