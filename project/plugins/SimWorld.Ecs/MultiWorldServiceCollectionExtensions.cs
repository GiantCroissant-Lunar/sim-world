using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Causality;
using SimWorld.Abstractions.Ecs;
using SimWorld.Geology.Abstractions;
using SimWorld.Abstractions.Readers;
using SimWorld.Ecs.StateBuilder;
using SimWorld.Ecs.Views;
using SimWorld.Ecs.Worlds;
using SimWorld.Time;
using Plate.Resilience;
using Plate.Resilience.Polly;

namespace SimWorld.Ecs;

/// <summary>
/// Extension methods for registering RFC-012 multi-world ECS services.
/// </summary>
public static class MultiWorldServiceCollectionExtensions
{
    /// <summary>
    /// Adds multi-world ECS services to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="config">Optional simulation configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddMultiWorldEcs(
        this IServiceCollection services,
        string worldId,
        MultiWorldSimulationConfig? config = null)
    {
        services.TryAddSingleton<IResilienceService, PollyResilienceService>();
        services.TryAddSingleton(sp =>
        {
            var policyRegistry = new ResiliencePolicyRegistry();
            policyRegistry.SetPolicy("simworld.climate.service", new ResiliencePolicyOptions
            {
                RetryCount = 2,
                RetryBaseDelay = TimeSpan.FromMilliseconds(50)
            });
            policyRegistry.SetPolicy("simworld.culture.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(50)
            });
            policyRegistry.SetPolicy("simworld.geology.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.hydrology.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.language.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(50)
            });
            policyRegistry.SetPolicy("simworld.political.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.settlement.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.species.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.time.service", new ResiliencePolicyOptions
            {
                RetryCount = 0,
                RetryBaseDelay = TimeSpan.FromMilliseconds(0)
            });
            return policyRegistry;
        });
        services.TryAddSingleton<IResiliencePolicyProvider>(sp => sp.GetRequiredService<ResiliencePolicyRegistry>());

        // Register tick mapper
        services.AddSingleton<ITickMapper, TickMapper>();

        // Register shared read models (singletons for cross-world sharing)
        services.AddSingleton<InMemoryRegionTopologyView>();
        services.AddSingleton<IRegionTopologyView>(sp => sp.GetRequiredService<InMemoryRegionTopologyView>());

        // Register ECS state builder
        services.AddSingleton<IEcsStateBuilder>(sp =>
        {
            var logger = sp.GetService<ILogger<EcsStateBuilder>>();
            return new EcsStateBuilder(logger);
        });

        // Register worlds (singleton scoped to simulation lifetime)
        services.AddSingleton<IPhysicalWorld>(sp =>
        {
            var terrainConfig = sp.GetService<TerrainConfig>();
            var logger = sp.GetService<ILogger<PhysicalWorld>>();
            return new PhysicalWorld(worldId, terrainConfig, logger);
        });

        services.AddSingleton<IEcoWorld>(sp =>
        {
            var climateView = sp.GetService<IClimateView>();
            var regionView = sp.GetService<IRegionTopologyView>();
            var logger = sp.GetService<ILogger<EcoWorld>>();
            var hydrologyView = sp.GetService<IHydrologyView>();
            return new EcoWorld(worldId, climateView, regionView, logger, hydrologyView);
        });

        services.AddSingleton<ISocioCulturalWorld>(sp =>
        {
            var climateView = sp.GetService<IClimateView>();
            var regionView = sp.GetService<IRegionTopologyView>();
            var logger = sp.GetService<ILogger<SocioCulturalWorld>>();
            return new SocioCulturalWorld(worldId, climateView, regionView, logger);
        });

        // Register world registry
        services.AddSingleton<IWorldRegistry>(sp =>
        {
            var physical = sp.GetRequiredService<IPhysicalWorld>();
            var eco = sp.GetRequiredService<IEcoWorld>();
            var socioCultural = sp.GetRequiredService<ISocioCulturalWorld>();
            return new WorldRegistry(physical, eco, socioCultural);
        });

        // Register orchestrator
        services.AddSingleton<IMultiWorldOrchestrator>(sp =>
        {
            var registry = sp.GetRequiredService<IWorldRegistry>();
            var tickMapper = sp.GetRequiredService<ITickMapper>();
            var eventStore = sp.GetRequiredService<IEventStore>();
            var clock = sp.GetRequiredService<ICanonicalClock>();
            var causalityEngine = sp.GetService<ICausalityEngine>();
            var worldStateReader = sp.GetService<IWorldStateReader>();
            var logger = sp.GetService<ILogger<MultiWorldOrchestrator>>();

            return new MultiWorldOrchestrator(
                registry,
                tickMapper,
                eventStore,
                clock,
                worldId,
                causalityEngine,
                worldStateReader,
                config,
                logger);
        });

        return services;
    }

    /// <summary>
    /// Adds multi-world ECS services with custom tick ratios.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="physicalTickRatio">Physical world tick ratio.</param>
    /// <param name="ecoTickRatio">Eco world tick ratio.</param>
    /// <param name="socioCulturalTickRatio">Socio-cultural world tick ratio.</param>
    /// <param name="config">Optional simulation configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddMultiWorldEcs(
        this IServiceCollection services,
        string worldId,
        double physicalTickRatio,
        double ecoTickRatio,
        double socioCulturalTickRatio,
        MultiWorldSimulationConfig? config = null)
    {
        // Register custom tick mapper
        services.AddSingleton<ITickMapper>(
            new TickMapper(physicalTickRatio, ecoTickRatio, socioCulturalTickRatio));

        // Add remaining services
        return services.AddMultiWorldEcsCore(worldId, config);
    }

    private static IServiceCollection AddMultiWorldEcsCore(
        this IServiceCollection services,
        string worldId,
        MultiWorldSimulationConfig? config)
    {
        services.TryAddSingleton<IResilienceService, PollyResilienceService>();
        services.TryAddSingleton(sp =>
        {
            var policyRegistry = new ResiliencePolicyRegistry();
            policyRegistry.SetPolicy("simworld.climate.service", new ResiliencePolicyOptions
            {
                RetryCount = 2,
                RetryBaseDelay = TimeSpan.FromMilliseconds(50)
            });
            policyRegistry.SetPolicy("simworld.culture.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(50)
            });
            policyRegistry.SetPolicy("simworld.geology.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.hydrology.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.language.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(50)
            });
            policyRegistry.SetPolicy("simworld.political.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.settlement.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.species.service", new ResiliencePolicyOptions
            {
                RetryCount = 1,
                RetryBaseDelay = TimeSpan.FromMilliseconds(100)
            });
            policyRegistry.SetPolicy("simworld.time.service", new ResiliencePolicyOptions
            {
                RetryCount = 0,
                RetryBaseDelay = TimeSpan.FromMilliseconds(0)
            });
            return policyRegistry;
        });
        services.TryAddSingleton<IResiliencePolicyProvider>(sp => sp.GetRequiredService<ResiliencePolicyRegistry>());

        // Register worlds
        services.AddSingleton<IPhysicalWorld>(sp =>
        {
            var terrainConfig = sp.GetService<TerrainConfig>();
            var logger = sp.GetService<ILogger<PhysicalWorld>>();
            return new PhysicalWorld(worldId, terrainConfig, logger);
        });

        services.AddSingleton<IEcoWorld>(sp =>
        {
            var climateView = sp.GetService<IClimateView>();
            var regionView = sp.GetService<IRegionTopologyView>();
            var logger = sp.GetService<ILogger<EcoWorld>>();
            var hydrologyView = sp.GetService<IHydrologyView>();
            return new EcoWorld(worldId, climateView, regionView, logger, hydrologyView);
        });

        services.AddSingleton<ISocioCulturalWorld>(sp =>
        {
            var climateView = sp.GetService<IClimateView>();
            var regionView = sp.GetService<IRegionTopologyView>();
            var logger = sp.GetService<ILogger<SocioCulturalWorld>>();
            return new SocioCulturalWorld(worldId, climateView, regionView, logger);
        });

        // Register world registry
        services.AddSingleton<IWorldRegistry>(sp =>
        {
            var physical = sp.GetRequiredService<IPhysicalWorld>();
            var eco = sp.GetRequiredService<IEcoWorld>();
            var socioCultural = sp.GetRequiredService<ISocioCulturalWorld>();
            return new WorldRegistry(physical, eco, socioCultural);
        });

        // Register orchestrator
        services.AddSingleton<IMultiWorldOrchestrator>(sp =>
        {
            var registry = sp.GetRequiredService<IWorldRegistry>();
            var tickMapper = sp.GetRequiredService<ITickMapper>();
            var eventStore = sp.GetRequiredService<IEventStore>();
            var clock = sp.GetRequiredService<ICanonicalClock>();
            var causalityEngine = sp.GetService<ICausalityEngine>();
            var worldStateReader = sp.GetService<IWorldStateReader>();
            var logger = sp.GetService<ILogger<MultiWorldOrchestrator>>();

            return new MultiWorldOrchestrator(
                registry,
                tickMapper,
                eventStore,
                clock,
                worldId,
                causalityEngine,
                worldStateReader,
                config,
                logger);
        });

        return services;
    }
}
