using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Settlement;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Ecs.Systems.Settlement;

namespace SimWorld.Ecs;

/// <summary>
/// Extension methods for registering Settlement-related services with dependency injection.
/// </summary>
public static class SettlementServiceCollectionExtensions
{
    /// <summary>
    /// Registers all settlement-related services including ECS systems for RFC-006.
    /// </summary>
    public static IServiceCollection AddSettlementServices(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        // Settlement ECS Systems (RFC-006)
        services.AddScoped<SettlementLifecycleSystem>();
        services.AddScoped<PopulationDynamicsSystem>();

        return services;
    }
}
