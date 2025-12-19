using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions.Storage;
using SimWorld.Storage.Provider.RocksDb.Events;
using SimWorld.Storage.Provider.RocksDb.Graph;

namespace SimWorld.Storage.Provider.RocksDb.Infrastructure;

/// <summary>
/// Extension methods for registering storage providers based on profile configuration.
/// See RFC-026 §13 for configuration shape and §8 for profile definitions.
/// </summary>
public static class StorageProfileServiceCollectionExtensions
{
    /// <summary>
    /// Adds storage services based on the configured profile.
    /// Reads configuration from "SimWorld:Storage" section.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration root.</param>
    /// <returns>Service collection for chaining.</returns>
    public static IServiceCollection AddSimWorldStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));
        if (configuration is null) throw new ArgumentNullException(nameof(configuration));

        var options = new StorageProfileOptions();
        configuration.GetSection("SimWorld:Storage").Bind(options);

        return services.AddSimWorldStorage(options);
    }

    /// <summary>
    /// Adds storage services based on the provided profile options.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="options">Storage profile options.</param>
    /// <returns>Service collection for chaining.</returns>
    public static IServiceCollection AddSimWorldStorage(
        this IServiceCollection services,
        StorageProfileOptions options)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));
        if (options is null) throw new ArgumentNullException(nameof(options));

        services.AddSingleton(options);

        // Register document store based on provider
        RegisterDocumentStore(services, options);

        // Register graph store based on provider
        RegisterGraphStore(services, options);

        // Register event store based on provider
        RegisterEventStore(services, options);

        return services;
    }

    /// <summary>
    /// Adds the embedded storage profile (LiteDB + LMDB/RocksDB).
    /// Convenience method for the most common local dev scenario.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configure">Optional configuration callback.</param>
    /// <returns>Service collection for chaining.</returns>
    public static IServiceCollection AddEmbeddedStorageProfile(
        this IServiceCollection services,
        Action<StorageProfileOptions>? configure = null)
    {
        var options = new StorageProfileOptions
        {
            Profile = StorageProfiles.Embedded
        };
        configure?.Invoke(options);

        return services.AddSimWorldStorage(options);
    }

    /// <summary>
    /// Adds the in-memory storage profile (all in-memory stores).
    /// Useful for testing scenarios.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>Service collection for chaining.</returns>
    public static IServiceCollection AddInMemoryStorageProfile(this IServiceCollection services)
    {
        var options = new StorageProfileOptions
        {
            Profile = StorageProfiles.InMemory
        };

        return services.AddSimWorldStorage(options);
    }

    private static void RegisterDocumentStore(IServiceCollection services, StorageProfileOptions options)
    {
        var provider = options.GetDocumentProvider();

        switch (provider)
        {
            case StorageProviders.LiteDB:
                // LiteDB document store - registered by SimWorld.Storage.Documents.LiteDB
                // We just ensure the options are available for that registration
                services.TryAddSingleton<IDocumentStoreFactory, EmbeddedDocumentStoreFactory>();
                break;

            case StorageProviders.InMemory:
                // InMemory document store - registered by SimWorld.Storage.InMemory
                services.TryAddSingleton<IDocumentStoreFactory, InMemoryDocumentStoreFactory>();
                break;

            case StorageProviders.ArangoDB:
                // ArangoDB document store - registered by SimWorld.Storage.Documents.ArangoDB
                // Marker service to indicate ArangoDB should be used
                services.TryAddSingleton<IDocumentStoreFactory, ArangoDocumentStoreFactory>();
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown document provider: {provider}. " +
                    $"Valid providers: {StorageProviders.LiteDB}, {StorageProviders.InMemory}, {StorageProviders.ArangoDB}");
        }
    }

    private static void RegisterGraphStore(IServiceCollection services, StorageProfileOptions options)
    {
        var provider = options.GetGraphProvider();

        switch (provider)
        {
            case StorageProviders.RocksDb:
                // Register embedded storage factory for LMDB/RocksDB
                var embeddedOptions = new EmbeddedStorageOptions
                {
                    BasePath = options.BasePath,
                    MaxDatabaseSize = options.MaxDatabaseSize
                };
                services.TryAddSingleton(embeddedOptions);
                services.TryAddSingleton<EmbeddedStoreFactory>();
                services.TryAddSingleton<IGraphStoreFactory, EmbeddedGraphStoreFactory>();
                break;

            case StorageProviders.InMemory:
                services.TryAddSingleton<IGraphStoreFactory, InMemoryGraphStoreFactory>();
                break;

            case StorageProviders.ArangoDB:
                services.TryAddSingleton<IGraphStoreFactory, ArangoGraphStoreFactory>();
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown graph provider: {provider}. " +
                    $"Valid providers: {StorageProviders.RocksDb}, {StorageProviders.InMemory}, {StorageProviders.ArangoDB}");
        }
    }

    private static void RegisterEventStore(IServiceCollection services, StorageProfileOptions options)
    {
        var provider = options.GetEventProvider();

        switch (provider)
        {
            case StorageProviders.RocksDb:
                // Register embedded storage factory for LMDB/RocksDB
                var embeddedOptions = new EmbeddedStorageOptions
                {
                    BasePath = options.BasePath,
                    MaxDatabaseSize = options.MaxDatabaseSize
                };
                services.TryAddSingleton(embeddedOptions);
                services.TryAddSingleton<EmbeddedStoreFactory>();
                services.TryAddSingleton<IEventStoreFactory, EmbeddedEventStoreFactory>();
                break;

            case StorageProviders.InMemory:
                services.TryAddSingleton<IEventStoreFactory, InMemoryEventStoreFactory>();
                break;

            case StorageProviders.ArangoDB:
                services.TryAddSingleton<IEventStoreFactory, ArangoEventStoreFactory>();
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown event provider: {provider}. " +
                    $"Valid providers: {StorageProviders.RocksDb}, {StorageProviders.InMemory}, {StorageProviders.ArangoDB}");
        }
    }
}

#region Store Factory Interfaces

/// <summary>
/// Factory interface for creating document stores.
/// Allows per-world document store creation.
/// </summary>
public interface IDocumentStoreFactory
{
    /// <summary>
    /// Gets or creates a document store for the specified world.
    /// </summary>
    IDocumentStore GetDocumentStore(string worldId);
}

/// <summary>
/// Factory interface for creating graph stores.
/// Allows per-world graph store creation with document resolution.
/// </summary>
public interface IGraphStoreFactory
{
    /// <summary>
    /// Gets or creates a graph store for the specified world.
    /// </summary>
    IGraphStore GetGraphStore(string worldId, IDocumentStore? documentStore = null);
}

/// <summary>
/// Factory interface for creating event stores.
/// Allows per-world event store creation.
/// </summary>
public interface IEventStoreFactory
{
    /// <summary>
    /// Gets or creates an event store for the specified world.
    /// </summary>
    IEventStore GetEventStore(string worldId);
}

#endregion

#region Embedded Store Factories

/// <summary>
/// Factory for creating embedded (LiteDB) document stores.
/// </summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal sealed class EmbeddedDocumentStoreFactory : IDocumentStoreFactory
{
    private readonly StorageProfileOptions _options;
    private readonly ILoggerFactory? _loggerFactory;

    public EmbeddedDocumentStoreFactory(
        StorageProfileOptions options,
        ILoggerFactory? loggerFactory = null)
    {
        _options = options;
        _loggerFactory = loggerFactory;
    }

    public IDocumentStore GetDocumentStore(string worldId)
    {
        // This is a marker factory - actual LiteDB registration happens via
        // AddLiteDbDocumentStore() which should be called by the host
        throw new InvalidOperationException(
            "EmbeddedDocumentStoreFactory requires AddLiteDbDocumentStore() to be called. " +
            "Ensure SimWorld.Storage.Documents.LiteDB is referenced and configured.");
    }
}

/// <summary>
/// Factory for creating embedded (LMDB/RocksDB) graph stores.
/// </summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal sealed class EmbeddedGraphStoreFactory : IGraphStoreFactory
{
    private readonly EmbeddedStoreFactory _embeddedFactory;

    public EmbeddedGraphStoreFactory(EmbeddedStoreFactory embeddedFactory)
    {
        _embeddedFactory = embeddedFactory;
    }

    public IGraphStore GetGraphStore(string worldId, IDocumentStore? documentStore = null)
    {
        return documentStore != null
            ? _embeddedFactory.CreateGraphStore(worldId, documentStore)
            : _embeddedFactory.CreateGraphStore(worldId);
    }
}

/// <summary>
/// Factory for creating embedded (LMDB/RocksDB) event stores.
/// </summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal sealed class EmbeddedEventStoreFactory : IEventStoreFactory
{
    private readonly EmbeddedStoreFactory _embeddedFactory;

    public EmbeddedEventStoreFactory(EmbeddedStoreFactory embeddedFactory)
    {
        _embeddedFactory = embeddedFactory;
    }

    public IEventStore GetEventStore(string worldId)
    {
        return _embeddedFactory.CreateEventStore(worldId);
    }
}

#endregion

#region InMemory Store Factories

/// <summary>
/// Factory for creating in-memory document stores.
/// </summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal sealed class InMemoryDocumentStoreFactory : IDocumentStoreFactory
{
    private readonly ILoggerFactory? _loggerFactory;
    private readonly Dictionary<string, IDocumentStore> _stores = new();
    private readonly object _lock = new();

    public InMemoryDocumentStoreFactory(ILoggerFactory? loggerFactory = null)
    {
        _loggerFactory = loggerFactory;
    }

    public IDocumentStore GetDocumentStore(string worldId)
    {
        lock (_lock)
        {
            if (_stores.TryGetValue(worldId, out var existing))
                return existing;

            var store = new SimWorld.Storage.InMemory.InMemoryDocumentStore();
            _stores[worldId] = store;
            return store;
        }
    }
}

/// <summary>
/// Factory for creating in-memory graph stores.
/// </summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal sealed class InMemoryGraphStoreFactory : IGraphStoreFactory
{
    private readonly IDocumentStoreFactory _documentStoreFactory;
    private readonly Dictionary<string, IGraphStore> _stores = new();
    private readonly object _lock = new();

    public InMemoryGraphStoreFactory(IDocumentStoreFactory documentStoreFactory)
    {
        _documentStoreFactory = documentStoreFactory;
    }

    public IGraphStore GetGraphStore(string worldId, IDocumentStore? documentStore = null)
    {
        lock (_lock)
        {
            if (_stores.TryGetValue(worldId, out var existing))
                return existing;

            var docStore = documentStore ?? _documentStoreFactory.GetDocumentStore(worldId);
            var store = new SimWorld.Storage.InMemory.InMemoryGraphStore(docStore);
            _stores[worldId] = store;
            return store;
        }
    }
}

/// <summary>
/// Factory for creating in-memory event stores.
/// </summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal sealed class InMemoryEventStoreFactory : IEventStoreFactory
{
    private readonly Dictionary<string, IEventStore> _stores = new();
    private readonly object _lock = new();

    public IEventStore GetEventStore(string worldId)
    {
        lock (_lock)
        {
            if (_stores.TryGetValue(worldId, out var existing))
                return existing;

            var store = new SimWorld.Storage.InMemory.InMemoryEventStore();
            _stores[worldId] = store;
            return store;
        }
    }
}

#endregion

#region ArangoDB Store Factories (Placeholder)

/// <summary>
/// Factory for creating ArangoDB document stores.
/// Requires SimWorld.Storage.Documents.ArangoDB package.
/// </summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal sealed class ArangoDocumentStoreFactory : IDocumentStoreFactory
{
    public IDocumentStore GetDocumentStore(string worldId)
    {
        throw new InvalidOperationException(
            "ArangoDB document store requires SimWorld.Storage.Documents.ArangoDB package " +
            "and explicit configuration. See RFC-026 for migration guidance.");
    }
}

/// <summary>
/// Factory for creating ArangoDB graph stores.
/// Requires SimWorld.Storage.Graphs.ArangoDB package.
/// </summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal sealed class ArangoGraphStoreFactory : IGraphStoreFactory
{
    public IGraphStore GetGraphStore(string worldId, IDocumentStore? documentStore = null)
    {
        throw new InvalidOperationException(
            "ArangoDB graph store requires SimWorld.Storage.Graphs.ArangoDB package " +
            "and explicit configuration. See RFC-026 for migration guidance.");
    }
}

/// <summary>
/// Factory for creating ArangoDB event stores.
/// Requires SimWorld.Storage.Events.ArangoDB package.
/// </summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by DI; may appear unused to static analysis.")]
internal sealed class ArangoEventStoreFactory : IEventStoreFactory
{
    public IEventStore GetEventStore(string worldId)
    {
        throw new InvalidOperationException(
            "ArangoDB event store requires SimWorld.Storage.Events.ArangoDB package " +
            "and explicit configuration. See RFC-026 for migration guidance.");
    }
}

#endregion
