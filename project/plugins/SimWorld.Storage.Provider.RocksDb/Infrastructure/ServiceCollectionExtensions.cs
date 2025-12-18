using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions.Storage;
using SimWorld.Storage.Provider.RocksDb.Events;
using SimWorld.Storage.Provider.RocksDb.Graph;

namespace SimWorld.Storage.Provider.RocksDb.Infrastructure;

/// <summary>
/// Extension methods for configuring embedded storage providers.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the embedded storage provider using LMDB.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configure">Optional configuration callback.</param>
    /// <returns>Service collection for chaining.</returns>
    public static IServiceCollection AddEmbeddedStorageProvider(
        this IServiceCollection services,
        Action<EmbeddedStorageOptions>? configure = null)
    {
        var options = new EmbeddedStorageOptions();
        configure?.Invoke(options);

        services.AddSingleton(options);

        // Register factory for creating world-specific stores
        services.TryAddSingleton<EmbeddedStoreFactory>();

        return services;
    }

    /// <summary>
    /// Adds a world-specific graph store using LMDB.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="worldId">World identifier.</param>
    /// <param name="vertexResolver">Optional callback to resolve vertex data.</param>
    /// <returns>Service collection for chaining.</returns>
    public static IServiceCollection AddEmbeddedGraphStore(
        this IServiceCollection services,
        string worldId,
        Func<string, Type, object?>? vertexResolver = null)
    {
        services.AddScoped<IGraphStore>(sp =>
        {
            var factory = sp.GetRequiredService<EmbeddedStoreFactory>();
            return factory.CreateGraphStore(worldId, vertexResolver);
        });

        return services;
    }

    /// <summary>
    /// Adds a world-specific event store using LMDB.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="worldId">World identifier.</param>
    /// <returns>Service collection for chaining.</returns>
    public static IServiceCollection AddEmbeddedEventStore(
        this IServiceCollection services,
        string worldId)
    {
        services.AddScoped<IEventStore>(sp =>
        {
            var factory = sp.GetRequiredService<EmbeddedStoreFactory>();
            return factory.CreateEventStore(worldId);
        });

        return services;
    }
}

/// <summary>
/// Factory for creating world-specific embedded stores.
/// </summary>
public sealed class EmbeddedStoreFactory : IDisposable
{
    private readonly EmbeddedStorageOptions _options;
    private readonly ILoggerFactory? _loggerFactory;
    private readonly Dictionary<string, IKeyValueStore> _graphStores = new();
    private readonly Dictionary<string, IKeyValueStore> _eventStores = new();
    private readonly object _lock = new();
    private bool _disposed;

    /// <summary>
    /// Creates a new embedded store factory.
    /// </summary>
    public EmbeddedStoreFactory(
        EmbeddedStorageOptions options,
        ILoggerFactory? loggerFactory = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _loggerFactory = loggerFactory;
    }

    /// <summary>
    /// Creates or gets a graph store for the specified world.
    /// </summary>
    public IGraphStore CreateGraphStore(string worldId, Func<string, Type, object?>? vertexResolver = null)
    {
        var kvStore = GetOrCreateKvStore(_graphStores, worldId, _options.GetGraphsPath(worldId));
        var logger = _loggerFactory?.CreateLogger<LmdbGraphStore>();
        return new LmdbGraphStore(kvStore, vertexResolver, logger);
    }

    /// <summary>
    /// Creates or gets an event store for the specified world.
    /// </summary>
    public IEventStore CreateEventStore(string worldId)
    {
        var kvStore = GetOrCreateKvStore(_eventStores, worldId, _options.GetEventsPath(worldId));
        var logger = _loggerFactory?.CreateLogger<LmdbEventStore>();
        return new LmdbEventStore(kvStore, worldId, logger);
    }

    private IKeyValueStore GetOrCreateKvStore(Dictionary<string, IKeyValueStore> cache, string worldId, string path)
    {
        lock (_lock)
        {
            if (cache.TryGetValue(worldId, out var existing))
            {
                return existing;
            }

            var logger = _loggerFactory?.CreateLogger<InMemoryKeyValueStore>();
            var store = new InMemoryKeyValueStore(path, _options.MaxDatabaseSize, logger);
            cache[worldId] = store;
            return store;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        lock (_lock)
        {
            foreach (var store in _graphStores.Values)
            {
                store.Dispose();
            }
            _graphStores.Clear();

            foreach (var store in _eventStores.Values)
            {
                store.Dispose();
            }
            _eventStores.Clear();
        }
    }
}
