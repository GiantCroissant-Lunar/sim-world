using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions.Storage;
using SimWorld.Storage.InMemory;

namespace Microsoft.Extensions.DependencyInjection;

public static class InMemoryGraphStoreServiceCollectionExtensions
{
    public static IServiceCollection AddInMemoryGraphStore(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<InMemoryGraphStore>();
        services.AddSingleton<IGraphStore>(sp => sp.GetRequiredService<InMemoryGraphStore>());

        return services;
    }
}
