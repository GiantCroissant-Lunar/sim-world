using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Language.Abstractions;
using SimWorld.Storage.ArangoDB.Repositories;

namespace Microsoft.Extensions.DependencyInjection;

public static class SimWorldArangoEtymologyServiceCollectionExtensions
{
    public static IServiceCollection AddSimWorldArangoEtymologyService(
        this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddScoped<IEtymologyService, ArangoEtymologyService>();

        return services;
    }
}
