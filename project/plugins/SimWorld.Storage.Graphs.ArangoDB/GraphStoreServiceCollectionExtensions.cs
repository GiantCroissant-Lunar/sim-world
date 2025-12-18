using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions.Storage;
using SimWorld.Storage.ArangoDB;

namespace SimWorld.Storage.Graphs.ArangoDB;

/// <summary>
/// Extension methods for registering ArangoDB graph store services with dependency injection.
/// </summary>
public static class GraphStoreServiceCollectionExtensions
{
    /// <summary>
    /// Registers the ArangoDB graph store implementation with the service collection.
    /// </summary>
    public static IServiceCollection AddArangoDbGraphStore(
        this IServiceCollection services,
        ArangoDbOptions options)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));
        if (options is null) throw new ArgumentNullException(nameof(options));

        services.AddSingleton(sp => new ArangoDbContext(options));
        services.AddSingleton<IGraphStore>(sp => new ArangoGraphStore(sp.GetRequiredService<ArangoDbContext>()));

        return services;
    }

    /// <summary>
    /// Registers the ArangoDB graph store implementation with the service collection using a configuration action.
    /// </summary>
    public static IServiceCollection AddArangoDbGraphStore(
        this IServiceCollection services,
        Action<ArangoDbOptions> configureOptions)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));
        if (configureOptions is null) throw new ArgumentNullException(nameof(configureOptions));

        var options = new ArangoDbOptions();
        configureOptions(options);
        return services.AddArangoDbGraphStore(options);
    }
}
