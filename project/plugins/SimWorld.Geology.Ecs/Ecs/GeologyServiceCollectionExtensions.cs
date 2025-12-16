using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Geology.Ecs.Systems;
using SimWorld.Geology.Policies;
using SimWorld.Geology.Services;
using SimWorld.Geology.Abstractions;

namespace SimWorld.Geology.Ecs;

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
        services.AddSingleton<SimWorld.Geology.Ecs.Geology.TectonicEngine>();
        services.AddSingleton<SimWorld.Geology.Ecs.Geology.ErosionEngine>();
        services.AddSingleton<SimWorld.Geology.Ecs.Geology.HeightfieldSimulator>();

        // Terrain management
        services.AddSingleton<TerrainSourceManager>();
        services.AddSingleton<ITerrainKeyframeService, TerrainKeyframeService>();
        services.AddSingleton<IHeightfieldKeyframeStore, InMemoryHeightfieldKeyframeStore>();
        services.AddSingleton<IHeightfieldService, HeightfieldService>();

        // Significance policies
        services.AddSingleton<ISignificancePolicy, GeologySignificancePolicy>(sp =>
            GeologySignificancePolicy.Default);

        // ECS Systems
        services.AddScoped<IGeologySystem, GeologySystem>();

        return services;
    }
}
