using SimWorld.Events.Versioning;
using SimWorld.EventSourcing.Migration;

namespace SimWorld.Console.Command.Infrastructure;

/// <summary>
/// Shared context for CLI commands providing access to versioning services.
/// </summary>
public sealed class CliContext : IDisposable
{
    private readonly EventSchemaRegistry _registry;
    private readonly SchemaRegistryLoader _loader;
    private readonly MigrationChain _migrationChain;
    private bool _schemasLoaded;

    public CliContext()
    {
        _registry = new EventSchemaRegistry();
        _loader = new SchemaRegistryLoader(_registry);
        _migrationChain = new MigrationChain();
    }

    /// <summary>
    /// Gets the event schema registry.
    /// </summary>
    public EventSchemaRegistry Registry => _registry;

    /// <summary>
    /// Gets the schema registry loader.
    /// </summary>
    public SchemaRegistryLoader Loader => _loader;

    /// <summary>
    /// Gets the migration chain.
    /// </summary>
    public MigrationChain MigrationChain => _migrationChain;

    /// <summary>
    /// Ensures schemas are loaded from the specified directory.
    /// </summary>
    public void EnsureSchemasLoaded(string schemasDirectory)
    {
        if (_schemasLoaded)
            return;

        var eventsDir = Path.Combine(schemasDirectory, "events");
        var entitiesDir = Path.Combine(schemasDirectory, "entities");

        if (Directory.Exists(eventsDir))
        {
            _loader.LoadFromDirectoryAsync(eventsDir, isEntitySchema: false).GetAwaiter().GetResult();
        }

        if (Directory.Exists(entitiesDir))
        {
            _loader.LoadFromDirectoryAsync(entitiesDir, isEntitySchema: true).GetAwaiter().GetResult();
        }

        _schemasLoaded = true;
    }

    /// <summary>
    /// Creates an event version provider from the current registry.
    /// </summary>
    public IEventVersionProvider CreateVersionProvider(string? applicationVersion = null)
    {
        return new EventVersionProvider(_registry, applicationVersion);
    }

    /// <summary>
    /// Creates a world compatibility checker from the current registry.
    /// </summary>
    public IWorldCompatibilityChecker CreateCompatibilityChecker(string? applicationVersion = null)
    {
        return new WorldCompatibilityChecker(_registry, logger: null, applicationVersion);
    }

    public void Dispose()
    {
        // Currently no resources to dispose
    }
}
