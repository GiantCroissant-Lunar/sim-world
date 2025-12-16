using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions.Storage;
using SimWorld.Storage.Documents.LiteDB;

namespace Microsoft.Extensions.DependencyInjection;

public static class LiteDbDocumentStoreServiceCollectionExtensions
{
    public static IServiceCollection AddLiteDbDocumentStore(
        this IServiceCollection services,
        Action<LiteDbDocumentStoreOptions>? configure = null)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        var options = new LiteDbDocumentStoreOptions();
        configure?.Invoke(options);

        services.AddSingleton(options);
        services.AddSingleton<IDocumentStore, LiteDbDocumentStore>();

        return services;
    }
}
