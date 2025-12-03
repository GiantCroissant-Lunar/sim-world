using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Ecs.Geology;
using SimWorld.Ecs.Policies;
using SimWorld.Ecs.Systems;

namespace SimWorld.Ecs;

/// <summary>
/// Extension methods for registering Geology-related services with dependency injection.
/// </summary>
public static class GeologyServiceCollectionExtensions
{
    /// <summary>
    /// Registers all geology-related services including simulation engines, policies, and ECS systems.
    /// </summary>
    public static IServiceCollection AddGeologyServices(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        // Core simulation engines
        services.AddSingleton<TectonicEngine>();
        services.AddSingleton<ErosionEngine>();
        services.AddSingleton<HeightfieldSimulator>();
        services.AddSingleton<HeightfieldImporter>();

        // Terrain management
        services.AddSingleton<TerrainSourceManager>();

        // Significance policies
        services.AddSingleton<ISignificancePolicy, GeologySignificancePolicy>(sp =>
            GeologySignificancePolicy.Default);

        // ECS Systems
        services.AddScoped<IGeologySystem, GeologySystem>();

        return services;
    }
}
