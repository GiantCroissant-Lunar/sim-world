using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Political;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Ecs.Systems.Political;

namespace SimWorld.Ecs;

/// <summary>
/// Extension methods for registering Political-related services with dependency injection.
/// </summary>
public static class PoliticalServiceCollectionExtensions
{
    /// <summary>
    /// Registers all political-related services including ECS systems for RFC-006.
    /// </summary>
    public static IServiceCollection AddPoliticalServices(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        // Political ECS Systems (RFC-006)
        services.AddScoped<SuccessionSystem>();
        services.AddScoped<StateFormationSystem>();
        services.AddScoped<WarSystem>();
        services.AddScoped<TreatySystem>();

        return services;
    }
}
