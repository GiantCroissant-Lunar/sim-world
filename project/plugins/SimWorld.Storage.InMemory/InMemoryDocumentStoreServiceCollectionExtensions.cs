using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions.Storage;

namespace Microsoft.Extensions.DependencyInjection;

public static class InMemoryDocumentStoreServiceCollectionExtensions
{
    public static IServiceCollection AddInMemoryDocumentStore(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<SimWorld.Storage.InMemory.InMemoryDocumentStore>();
        services.AddSingleton<IDocumentStore>(sp => sp.GetRequiredService<SimWorld.Storage.InMemory.InMemoryDocumentStore>());

        return services;
    }
}
