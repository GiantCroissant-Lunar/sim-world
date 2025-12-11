using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using SimWorld.Events.Versioning;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// Extension methods for registering RFC-011 versioning and migration services.
/// </summary>
public static class VersioningServiceCollectionExtensions
{
    /// <summary>
    /// Adds the core versioning and migration services to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="applicationVersion">Optional application version override.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSimWorldVersioning(
        this IServiceCollection services,
        string? applicationVersion = null)
    {
        // Register EventSchemaRegistry as singleton
        services.TryAddSingleton<EventSchemaRegistry>();

        // Register EventVersionProvider
        services.TryAddSingleton<IEventVersionProvider>(sp =>
        {
            var registry = sp.GetRequiredService<EventSchemaRegistry>();
            return new EventVersionProvider(registry, applicationVersion);
        });

        // Register MigrationChain as singleton
        services.TryAddSingleton<MigrationChain>();

        // Register WorldCompatibilityChecker
        services.TryAddSingleton<IWorldCompatibilityChecker>(sp =>
        {
            var registry = sp.GetRequiredService<EventSchemaRegistry>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<WorldCompatibilityChecker>>();
            return new WorldCompatibilityChecker(registry, logger, applicationVersion);
        });

        // Register SchemaRegistryLoader
        services.TryAddSingleton(sp =>
        {
            var registry = sp.GetRequiredService<EventSchemaRegistry>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<SchemaRegistryLoader>>();
            return new SchemaRegistryLoader(registry, logger);
        });

        // Register MigrationChainBuilder
        services.TryAddSingleton<MigrationChainBuilder>();

        return services;
    }

    /// <summary>
    /// Adds migration services including WorldMigrationService.
    /// Requires an IEventStore and IWorldMetadataStore to be registered.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSimWorldMigration(this IServiceCollection services)
    {
        // Register WorldMigrationService
        services.TryAddScoped<IWorldMigrationService>(sp =>
        {
            var eventStore = sp.GetRequiredService<Storage.IEventStore>();
            var schemaRegistry = sp.GetRequiredService<EventSchemaRegistry>();
            var migrationChain = sp.GetRequiredService<MigrationChain>();
            var compatibilityChecker = sp.GetRequiredService<IWorldCompatibilityChecker>();
            var metadataStore = sp.GetRequiredService<IWorldMetadataStore>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<WorldMigrationService>>();
            return new WorldMigrationService(eventStore, schemaRegistry, migrationChain,
                compatibilityChecker, metadataStore, logger);
        });

        return services;
    }

    /// <summary>
    /// Registers an in-memory world metadata store.
    /// Useful for testing or simple scenarios.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddInMemoryWorldMetadataStore(this IServiceCollection services)
    {
        services.TryAddSingleton<IWorldMetadataStore, InMemoryWorldMetadataStore>();
        return services;
    }

    /// <summary>
    /// Registers a file-based world metadata store.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="basePath">Base directory for metadata files.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddFileWorldMetadataStore(
        this IServiceCollection services,
        string basePath)
    {
        services.TryAddSingleton<IWorldMetadataStore>(sp =>
        {
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<FileWorldMetadataStore>>();
            return new FileWorldMetadataStore(basePath, logger);
        });
        return services;
    }

    /// <summary>
    /// Scans assemblies for IEventMigrator implementations and registers them.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="assemblies">Assemblies to scan for migrators.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddMigratorsFromAssemblies(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        // Use a post-configuration action to build the migration chain
        services.AddSingleton(sp =>
        {
            var chain = new MigrationChain();
            var builder = new MigrationChainBuilder();

            foreach (var assembly in assemblies)
            {
                var builtChain = builder.Build(new[] { assembly });
                // Transfer migrators from built chain (MigrationChainBuilder creates a new chain)
            }

            // Scan assemblies directly
            foreach (var assembly in assemblies)
            {
                var migratorTypes = assembly.GetTypes()
                    .Where(t => typeof(SimWorld.Events.Migration.IEventMigrator).IsAssignableFrom(t)
                                && !t.IsAbstract
                                && !t.IsInterface);

                foreach (var type in migratorTypes)
                {
                    try
                    {
                        var migrator = (SimWorld.Events.Migration.IEventMigrator)Activator.CreateInstance(type)!;
                        chain.Register(migrator);
                    }
                    catch
                    {
                        // Skip migrators that can't be instantiated without parameters
                    }
                }
            }

            return chain;
        });

        return services;
    }

    /// <summary>
    /// Scans assemblies for ICollectionMigrator implementations and registers them
    /// in a CollectionMigrationChain for snapshot migration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="assemblies">Assemblies to scan for collection migrators.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddCollectionMigratorsFromAssemblies(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        services.AddSingleton(sp =>
        {
            var chain = new CollectionMigrationChain();

            foreach (var assembly in assemblies)
            {
                var migratorTypes = assembly.GetTypes()
                    .Where(t => typeof(SimWorld.Events.Migration.ICollectionMigrator).IsAssignableFrom(t)
                                && !t.IsAbstract
                                && !t.IsInterface);

                foreach (var type in migratorTypes)
                {
                    try
                    {
                        var migrator = (SimWorld.Events.Migration.ICollectionMigrator)Activator.CreateInstance(type)!;
                        chain.Register(migrator);
                    }
                    catch
                    {
                        // Skip migrators that can't be instantiated without parameters
                    }
                }
            }

            return chain;
        });

        return services;
    }

    /// <summary>
    /// Loads schemas from a directory and registers them in the EventSchemaRegistry.
    /// This should be called during application startup.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="eventsSchemaDirectory">Directory containing event schema files.</param>
    /// <param name="entitiesSchemaDirectory">Optional directory containing entity schema files.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSchemasFromDirectory(
        this IServiceCollection services,
        string eventsSchemaDirectory,
        string? entitiesSchemaDirectory = null)
    {
        // Register a hosted service or use a factory to load schemas at startup
        services.AddSingleton<ISchemaDirectoryConfiguration>(new SchemaDirectoryConfiguration
        {
            EventsSchemaDirectory = eventsSchemaDirectory,
            EntitiesSchemaDirectory = entitiesSchemaDirectory
        });

        return services;
    }

    /// <summary>
    /// Adds a hosted service that loads schemas at application startup.
    /// Requires AddSimWorldVersioning() and AddSchemasFromDirectory() to be called first.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSchemaLoadingHostedService(this IServiceCollection services)
    {
        services.AddHostedService<SchemaLoadingHostedService>();
        return services;
    }
}

/// <summary>
/// Configuration for schema directory locations.
/// </summary>
public interface ISchemaDirectoryConfiguration
{
    /// <summary>
    /// Directory containing event schema files.
    /// </summary>
    string EventsSchemaDirectory { get; }

    /// <summary>
    /// Optional directory containing entity schema files.
    /// </summary>
    string? EntitiesSchemaDirectory { get; }
}

/// <summary>
/// Default implementation of schema directory configuration.
/// </summary>
internal sealed class SchemaDirectoryConfiguration : ISchemaDirectoryConfiguration
{
    public string EventsSchemaDirectory { get; init; } = string.Empty;
    public string? EntitiesSchemaDirectory { get; init; }
}
