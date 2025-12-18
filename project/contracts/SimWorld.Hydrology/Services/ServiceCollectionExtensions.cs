using Microsoft.Extensions.DependencyInjection;
using PluginArchi.Contracts;
using Plate.Resilience;

namespace SimWorld.Hydrology.Services.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddServicesServiceProxy(
        this IServiceCollection services,
        SelectionMode mode = SelectionMode.HighestPriority)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<SimWorld.Hydrology.Services.IService>(sp =>
        {
            var registry = sp.GetRequiredService<IRegistry>();

            SimWorld.Hydrology.Services.IService service = new SimWorld.Hydrology.Services.ProxyService(registry);

            var resilience = sp.GetService<IResilienceService>();
            var policyProvider = sp.GetService<IResiliencePolicyProvider>();
            if (resilience is not null && policyProvider is not null)
            {
                service = new SimWorld.Hydrology.Services.IServiceResilienceDecorator(service, resilience, policyProvider);
            }

            return service;
        });

        return services;
    }
}
