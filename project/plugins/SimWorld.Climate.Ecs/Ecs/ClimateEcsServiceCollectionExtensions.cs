using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions.Ecs;
using SimWorld.Climate.Abstractions;
using SimWorld.Climate.Ecs.Systems;
using SimWorld.Climate.Ecs.Views;
using SimWorld.Climate.Projectors;

namespace SimWorld.Climate.Ecs;

public static class ClimateEcsServiceCollectionExtensions
{
    public static IServiceCollection AddClimateEcsSystem(this IServiceCollection services)
    {
        services.AddSingleton<IClimateSystem, ClimateSystem>();
        return services;
    }

    public static IServiceCollection AddClimateEcsInMemoryView(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryClimateView>();
        services.AddSingleton<IClimateView>(sp => sp.GetRequiredService<InMemoryClimateView>());
        return services;
    }

    public static IServiceCollection AddClimateEcsProjectionView(
        this IServiceCollection services,
        string worldId)
    {
        services.AddSingleton<IClimateView>(sp =>
        {
            var reader = sp.GetRequiredService<IClimateProjectionReader>();
            return new ProjectionBackedClimateView(worldId, reader);
        });

        return services;
    }
}
