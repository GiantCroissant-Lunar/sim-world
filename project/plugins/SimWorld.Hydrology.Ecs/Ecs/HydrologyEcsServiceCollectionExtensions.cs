using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Ecs;
using SimWorld.Hydrology.Ecs.Systems;
using SimWorld.Hydrology.Ecs.Views;
using SimWorld.Hydrology.Projectors;

namespace SimWorld.Hydrology.Ecs;

/// <summary>
/// Extension methods for registering hydrology ECS services in the
/// dependency injection container.
/// </summary>
public static class HydrologyEcsServiceCollectionExtensions
{
    /// <summary>
    /// Registers the <see cref="IHydrologySystem"/> implementation.
    /// </summary>
    public static IServiceCollection AddHydrologyEcsSystem(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<SimWorld.Hydrology.Abstractions.IHydrologySystem, HydrologySystem>();
        return services;
    }

    /// <summary>
    /// Registers a projection-backed <see cref="IHydrologyView"/> for the
    /// specified world, using an <see cref="IHydrologyProjectionReader"/>
    /// as the backing store.
    /// </summary>
    public static IServiceCollection AddHydrologyEcsProjectionView(
        this IServiceCollection services,
        string worldId)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<IHydrologyView>(sp =>
        {
            var reader = sp.GetRequiredService<IHydrologyProjectionReader>();
            return new ProjectionBackedHydrologyView(worldId, reader);
        });

        return services;
    }
}
