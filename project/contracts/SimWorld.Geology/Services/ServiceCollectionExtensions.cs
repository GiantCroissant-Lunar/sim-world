using Microsoft.Extensions.DependencyInjection;
using PluginArchi.Contracts;
using Plate.Resilience;

namespace SimWorld.Geology.Services.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddServicesServiceProxy(
        this IServiceCollection services,
        SelectionMode mode = SelectionMode.HighestPriority)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<SimWorld.Geology.Services.IService>(sp =>
        {
            var registry = sp.GetRequiredService<IRegistry>();

            SimWorld.Geology.Services.IService service = new SimWorld.Geology.Services.ProxyService(registry);

            var resilience = sp.GetService<IResilienceService>();
            var policyProvider = sp.GetService<IResiliencePolicyProvider>();
            if (resilience is not null && policyProvider is not null)
            {
                service = new SimWorld.Geology.Services.IServiceResilienceDecorator(service, resilience, policyProvider);
            }

            return service;
        });

        return services;
    }
}
