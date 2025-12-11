using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.WorldCreation;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Extension methods for registering world-creation pipeline services.
/// </summary>
public static class WorldCreationServiceCollectionExtensions
{
    /// <summary>
    /// Registers the world-creation pipeline and supporting services.
    /// </summary>
    public static IServiceCollection AddWorldCreationPipeline(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        // Supporting services
        services.AddSingleton<WorldGenerationService>();

        // Stage services
        services.AddSingleton<GenesisEmitter>();
        services.AddSingleton<SpatialBootstrapper>();
        services.AddSingleton<PhysicalBootstrapper>();
        services.AddSingleton<PrimordialBootstrapper>();
        services.AddSingleton<SpeciesSeeder>();
        services.AddSingleton<CultureSeeder>();
        services.AddSingleton<WorldValidator>();

        // Pipeline
        services.AddSingleton<IWorldCreationPipeline, WorldCreationPipeline>();

        return services;
    }
}
