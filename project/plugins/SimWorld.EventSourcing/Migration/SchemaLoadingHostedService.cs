using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SimWorld.Core.Events.Versioning;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// Hosted service that loads schemas from configured directories at application startup.
/// Implements RFC-011 requirement for startup schema loading.
/// </summary>
public sealed class SchemaLoadingHostedService : IHostedService
{
    private readonly EventSchemaRegistry _registry;
    private readonly SchemaRegistryLoader _loader;
    private readonly ISchemaDirectoryConfiguration _config;
    private readonly ILogger<SchemaLoadingHostedService>? _logger;

    /// <summary>
    /// Creates a new SchemaLoadingHostedService.
    /// </summary>
    /// <param name="registry">The schema registry to populate.</param>
    /// <param name="loader">The loader to use.</param>
    /// <param name="config">Directory configuration.</param>
    /// <param name="logger">Optional logger.</param>
    public SchemaLoadingHostedService(
        EventSchemaRegistry registry,
        SchemaRegistryLoader loader,
        ISchemaDirectoryConfiguration config,
        ILogger<SchemaLoadingHostedService>? logger = null)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _loader = loader ?? throw new ArgumentNullException(nameof(loader));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger?.LogInformation("Loading schemas at application startup...");

        var totalLoaded = 0;

        // Load event schemas
        if (!string.IsNullOrEmpty(_config.EventsSchemaDirectory))
        {
            var eventsLoaded = await _loader.LoadFromDirectoryAsync(
                _config.EventsSchemaDirectory,
                isEntitySchema: false,
                cancellationToken);

            totalLoaded += eventsLoaded;
            _logger?.LogInformation("Loaded {Count} event schemas from {Directory}",
                eventsLoaded, _config.EventsSchemaDirectory);
        }

        // Load entity schemas
        if (!string.IsNullOrEmpty(_config.EntitiesSchemaDirectory))
        {
            var entitiesLoaded = await _loader.LoadFromDirectoryAsync(
                _config.EntitiesSchemaDirectory,
                isEntitySchema: true,
                cancellationToken);

            totalLoaded += entitiesLoaded;
            _logger?.LogInformation("Loaded {Count} entity schemas from {Directory}",
                entitiesLoaded, _config.EntitiesSchemaDirectory);
        }

        _logger?.LogInformation(
            "Schema loading complete. Total schemas: {Total}, Event types: {EventTypes}",
            totalLoaded,
            _registry.GetEventTypes().Count);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        // No cleanup needed
        return Task.CompletedTask;
    }
}
