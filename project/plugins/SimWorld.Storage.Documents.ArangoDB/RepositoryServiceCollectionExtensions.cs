using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Primordial;
using SimWorld.Climate.Abstractions;
using SimWorld.Culture.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Settlement;
using SimWorld.Geology.Abstractions;
using SimWorld.Hydrology.Abstractions;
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

        // Culture, settlement, language, and primordial repositories
        services.AddScoped<ICultureRepository, ArangoCultureRepository>();
        services.AddScoped<ISettlementRepository, ArangoSettlementRepository>();
        services.AddScoped<ILanguageRepository, ArangoLanguageRepository>();
        services.AddScoped<IPrimordialLexemeRepository, ArangoPrimordialLexemeRepository>();

        return services;
    }
}
