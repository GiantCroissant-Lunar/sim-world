using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Storage;

namespace Microsoft.Extensions.DependencyInjection;

public static class InMemoryEventStoreServiceCollectionExtensions
{
    public static IServiceCollection AddInMemoryEventStore(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<IEventStore, SimWorld.Storage.InMemory.InMemoryEventStore>();
        return services;
    }
}
