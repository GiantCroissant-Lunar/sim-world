using System;
using Microsoft.Extensions.DependencyInjection;

namespace SimWorld.Ecs;

/// <summary>
/// Extension methods for registering all RFC-006 related services with dependency injection.
/// </summary>
public static class Rfc006ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all RFC-006 services including Culture, Political, and Settlement ECS systems.
    /// </summary>
    public static IServiceCollection AddRfc006Services(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        // Register all RFC-006 domain services
        services.AddCultureServices();
        services.AddSettlementServices();

        services.AddSingleton<ISystemRegistrar, CultureSystemRegistrar>();
        services.AddSingleton<ISystemRegistrar, SettlementSystemRegistrar>();

        return services;
    }
}
