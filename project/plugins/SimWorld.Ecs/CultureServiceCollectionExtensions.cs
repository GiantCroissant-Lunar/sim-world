using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Culture;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Ecs.Systems.Culture;

namespace SimWorld.Ecs;

/// <summary>
/// Extension methods for registering Culture-related services with dependency injection.
/// </summary>
public static class CultureServiceCollectionExtensions
{
    /// <summary>
    /// Registers all culture-related services including ECS systems for RFC-006.
    /// </summary>
    public static IServiceCollection AddCultureServices(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        // Culture ECS Systems (RFC-006)
        services.AddScoped<CultureTraitSystem>();
        services.AddScoped<CultureValueSystem>();
        services.AddScoped<CultureSplitSystem>();
        services.AddScoped<MigrationSystem>();

        return services;
    }
}
