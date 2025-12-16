using Microsoft.Extensions.DependencyInjection;
using SimWorld.Species.Abstractions;
using SimWorld.Species.Ecs.Systems;

namespace SimWorld.Species.Ecs;

/// <summary>
/// Extension methods for registering species ECS services.
/// </summary>
public static class SpeciesEcsServiceCollectionExtensions
{
    /// <summary>
    /// Registers the <see cref="ISpeciesSystem"/> implementation.
    /// </summary>
    public static IServiceCollection AddSpeciesEcsSystem(this IServiceCollection services)
    {
        services.AddSingleton<ISpeciesSystem, SpeciesSystem>();
        return services;
    }
}
