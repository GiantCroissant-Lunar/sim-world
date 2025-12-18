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
/// Caches store instances per world to ensure singleton semantics within a world.
/// </summary>
public sealed class EmbeddedStoreFactory : IDisposable
{
    private readonly EmbeddedStorageOptions _options;
    private readonly ILoggerFactory? _loggerFactory;
    private readonly Dictionary<string, IKeyValueStore> _kvStores = new();
    private readonly Dictionary<string, LmdbGraphStore> _graphStores = new();
    private readonly Dictionary<string, LmdbEventStore> _eventStores = new();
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
    /// Returns the same instance for the same worldId to ensure lock/counter consistency.
    /// </summary>
    public IGraphStore CreateGraphStore(string worldId, Func<string, Type, object?>? vertexResolver = null)
    {
        lock (_lock)
        {
            ThrowIfDisposed();

            var cacheKey = $"graph:{worldId}";
            if (_graphStores.TryGetValue(cacheKey, out var existing))
            {
                return existing;
            }

            var kvStore = GetOrCreateKvStore($"graph-kv:{worldId}", _options.GetGraphsPath(worldId));
            var logger = _loggerFactory?.CreateLogger<LmdbGraphStore>();
            var store = new LmdbGraphStore(kvStore, vertexResolver, logger);
            _graphStores[cacheKey] = store;
            return store;
        }
    }

    /// <summary>
    /// Creates or gets a graph store for the specified world with document store resolution.
    /// Returns the same instance for the same worldId to ensure lock/counter consistency.
    /// </summary>
    public IGraphStore CreateGraphStore(string worldId, IDocumentStore documentStore)
    {
        lock (_lock)
        {
            ThrowIfDisposed();

            var cacheKey = $"graph:{worldId}";
            if (_graphStores.TryGetValue(cacheKey, out var existing))
            {
                return existing;
            }

            var kvStore = GetOrCreateKvStore($"graph-kv:{worldId}", _options.GetGraphsPath(worldId));
            var logger = _loggerFactory?.CreateLogger<LmdbGraphStore>();
            var store = new LmdbGraphStore(kvStore, documentStore, logger);
            _graphStores[cacheKey] = store;
            return store;
        }
    }

    /// <summary>
    /// Creates or gets an event store for the specified world.
    /// Returns the same instance for the same worldId to ensure lock/counter consistency.
    /// </summary>
    public IEventStore CreateEventStore(string worldId)
    {
        lock (_lock)
        {
            ThrowIfDisposed();

            var cacheKey = $"event:{worldId}";
            if (_eventStores.TryGetValue(cacheKey, out var existing))
            {
                return existing;
            }

            var kvStore = GetOrCreateKvStore($"event-kv:{worldId}", _options.GetEventsPath(worldId));
            var logger = _loggerFactory?.CreateLogger<LmdbEventStore>();
            var store = new LmdbEventStore(kvStore, worldId, logger);
            _eventStores[cacheKey] = store;
            return store;
        }
    }

    private IKeyValueStore GetOrCreateKvStore(string cacheKey, string path)
    {
        // Called under _lock
        if (_kvStores.TryGetValue(cacheKey, out var existing))
        {
            return existing;
        }

        var logger = _loggerFactory?.CreateLogger<InMemoryKeyValueStore>();
        var store = new InMemoryKeyValueStore(path, _options.MaxDatabaseSize, logger);
        _kvStores[cacheKey] = store;
        return store;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(EmbeddedStoreFactory));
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

            foreach (var store in _kvStores.Values)
            {
                store.Dispose();
            }
            _kvStores.Clear();
        }
    }
}
