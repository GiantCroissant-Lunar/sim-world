using Microsoft.Extensions.DependencyInjection;
using SimWorld.Storage;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;

namespace SimWorld.Storage.Events.ArangoDB;

/// <summary>
/// Extension methods for registering ArangoDB event store services with dependency injection.
/// </summary>
public static class EventStoreServiceCollectionExtensions
{
    /// <summary>
    /// Registers the ArangoDB event store implementation with the service collection.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="options">Configuration options for connecting to ArangoDB.</param>
    /// <returns>The service collection for method chaining.</returns>
    public static IServiceCollection AddArangoDbEventStore(
        this IServiceCollection services,
        ArangoDbOptions options)
    {
        // Register ArangoDB context as singleton for connection pooling
        services.AddSingleton(sp => new ArangoDbContext(options));

        // Register event store implementation
        services.AddSingleton<IEventStore>(sp =>
        {
            var context = sp.GetRequiredService<ArangoDbContext>();
            return new ArangoEventStore(context.Database);
        });

        return services;
    }

    /// <summary>
    /// Registers the ArangoDB event store implementation with the service collection using a configuration action.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="configureOptions">Action to configure the ArangoDB options.</param>
    /// <returns>The service collection for method chaining.</returns>
    public static IServiceCollection AddArangoDbEventStore(
        this IServiceCollection services,
        Action<ArangoDbOptions> configureOptions)
    {
        var options = new ArangoDbOptions();
        configureOptions(options);
        return services.AddArangoDbEventStore(options);
    }
}
