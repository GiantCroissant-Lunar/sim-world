using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using SimWorld.Storage.ArangoDB.Repositories;

namespace Microsoft.Extensions.DependencyInjection;

public static class SimWorldArangoRepositoryServiceCollectionExtensions
{
    public static IServiceCollection AddSimWorldArangoRepositories(
        this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        // Core repositories
        services.AddScoped<IWorldRepository, WorldRepository>();

        // RFC-005 repositories
        services.AddScoped<IGeologyRepository, GeologyRepository>();
        services.AddScoped<IClimateRepository, ClimateRepository>();
        services.AddScoped<IHydrologyRepository, HydrologyRepository>();

        return services;
    }
}
