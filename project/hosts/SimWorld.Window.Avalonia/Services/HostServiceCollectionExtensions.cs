using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Host.Abstractions;

namespace SimWorld.Window.Avalonia.Services;

/// <summary>
/// Extension methods for registering host services with DI.
/// </summary>
public static class HostServiceCollectionExtensions
{
    /// <summary>
    /// Adds the projected world state reader backed by domain services.
    /// Requires IEventStore, IWorldRepository, and IRegionRepository to be registered.
    /// </summary>
    public static IServiceCollection AddProjectedWorldStateReader(this IServiceCollection services)
    {
        services.AddSingleton<IWorldStateReader, ProjectedWorldStateReader>();
        return services;
    }

    /// <summary>
    /// Adds the fake world state reader for development/testing.
    /// </summary>
    public static IServiceCollection AddFakeWorldStateReader(this IServiceCollection services, string jsonPath = "")
    {
        services.AddSingleton<IWorldStateReader>(_ => new FakeWorldStateReader(jsonPath));
        return services;
    }

    /// <summary>
    /// Adds all projectors for state materialization.
    /// </summary>
    public static IServiceCollection AddProjectors(this IServiceCollection services)
    {
        // Register WorldStateProjector which implements IProjector
        services.AddSingleton<SimWorld.Projectors.WorldStateProjector>();
        services.AddSingleton<IProjector>(sp => sp.GetRequiredService<SimWorld.Projectors.WorldStateProjector>());

        return services;
    }
}
