using System.Text.Json;
using Microsoft.Extensions.Logging;
using SimWorld.Core.Events.Versioning;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// Loads schema definitions from JSON schema files and registers them in the <see cref="EventSchemaRegistry"/>.
/// Follows naming convention: {eventType}.v{version}.schema.json (e.g., speciation.v1.schema.json).
/// </summary>
public sealed class SchemaRegistryLoader
{
    private readonly EventSchemaRegistry _registry;
    private readonly ILogger<SchemaRegistryLoader>? _logger;

    /// <summary>
    /// Creates a new SchemaRegistryLoader.
    /// </summary>
    /// <param name="registry">The registry to populate.</param>
    /// <param name="logger">Optional logger.</param>
    public SchemaRegistryLoader(EventSchemaRegistry registry, ILogger<SchemaRegistryLoader>? logger = null)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _logger = logger;
    }

    /// <summary>
    /// Scans a directory for versioned schema files and registers them.
    /// </summary>
    /// <param name="schemaDirectory">Directory containing schema files.</param>
    /// <param name="isEntitySchema">Whether these are entity schemas (vs event schemas).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Number of schemas registered.</returns>
    public async Task<int> LoadFromDirectoryAsync(
        string schemaDirectory,
        bool isEntitySchema = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(schemaDirectory))
        {
            throw new ArgumentNullException(nameof(schemaDirectory));
        }

        if (!Directory.Exists(schemaDirectory))
        {
            _logger?.LogWarning("Schema directory not found: {Directory}", schemaDirectory);
            return 0;
        }

        var schemaFiles = Directory.GetFiles(schemaDirectory, "*.v*.schema.json", SearchOption.AllDirectories);
        var registered = 0;

        foreach (var filePath in schemaFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var schemaInfo = await ParseSchemaFileAsync(filePath, isEntitySchema, cancellationToken);
                if (schemaInfo != null)
                {
                    _registry.Register(schemaInfo);
                    registered++;
                    _logger?.LogDebug(
                        "Registered schema: {EventType} v{Version} from {File}",
                        schemaInfo.EventType,
                        schemaInfo.Version,
                        Path.GetFileName(filePath));
                }
            }
            catch (InvalidOperationException)
            {
                // Schema already registered, skip
                _logger?.LogDebug("Schema already registered from file: {File}", Path.GetFileName(filePath));
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Failed to parse schema file: {File}", filePath);
            }
        }

        _logger?.LogInformation(
            "Loaded {Count} {Type} schemas from {Directory}",
            registered,
            isEntitySchema ? "entity" : "event",
            schemaDirectory);

        return registered;
    }

    /// <summary>
    /// Parses a schema file and extracts metadata.
    /// Naming convention: {name}.v{version}.schema.json
    /// Optional metadata block in schema: $simworld with semanticVersion, releasedAt, severity.
    /// </summary>
    private async Task<EventSchemaInfo?> ParseSchemaFileAsync(
        string filePath,
        bool isEntitySchema,
        CancellationToken cancellationToken)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath); // e.g., "speciation.v1.schema"

        // Remove ".schema" suffix if present
        if (fileName.EndsWith(".schema", StringComparison.OrdinalIgnoreCase))
        {
            fileName = fileName[..^7];
        }

        // Parse version from filename: {name}.v{version}
        var lastDotIndex = fileName.LastIndexOf(".v", StringComparison.OrdinalIgnoreCase);
        if (lastDotIndex < 0)
        {
            _logger?.LogWarning("Cannot parse version from filename: {File}", Path.GetFileName(filePath));
            return null;
        }

        var name = fileName[..lastDotIndex];
        var versionStr = fileName[(lastDotIndex + 2)..];

        if (!int.TryParse(versionStr, out var version) || version < 1)
        {
            _logger?.LogWarning("Invalid version number in filename: {File}", Path.GetFileName(filePath));
            return null;
        }

        // Convert name to PascalCase for event type (e.g., "speciation" -> "Speciation")
        var eventType = ToPascalCase(name);

        // Read schema file for optional metadata
        var schemaJson = await File.ReadAllTextAsync(filePath, cancellationToken);
        var metadata = ExtractMetadata(schemaJson, eventType, version);

        return new EventSchemaInfo
        {
            EventType = eventType,
            Version = version,
            SemanticVersion = metadata.SemanticVersion,
            PayloadType = typeof(JsonDocument), // Generic payload type until strongly typed
            ReleasedAt = metadata.ReleasedAt,
            Severity = metadata.Severity,
            DeprecationMessage = metadata.DeprecationMessage,
            SuccessorVersion = metadata.SuccessorVersion
        };
    }

    private SchemaMetadata ExtractMetadata(string schemaJson, string eventType, int version)
    {
        var metadata = new SchemaMetadata
        {
            SemanticVersion = $"{version}.0.0",
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        };

        try
        {
            using var doc = JsonDocument.Parse(schemaJson);
            var root = doc.RootElement;

            // Look for $simworld metadata block
            if (root.TryGetProperty("$simworld", out var simworldMeta))
            {
                if (simworldMeta.TryGetProperty("semanticVersion", out var semVer))
                {
                    metadata.SemanticVersion = semVer.GetString() ?? metadata.SemanticVersion;
                }

                if (simworldMeta.TryGetProperty("releasedAt", out var released) &&
                    DateTimeOffset.TryParse(released.GetString(), out var releasedAt))
                {
                    metadata.ReleasedAt = releasedAt;
                }

                if (simworldMeta.TryGetProperty("severity", out var severity))
                {
                    var severityStr = severity.GetString();
                    metadata.Severity = severityStr?.ToLowerInvariant() switch
                    {
                        "nonbreaking" => SchemaChangeSeverity.NonBreaking,
                        "migrationrecommended" => SchemaChangeSeverity.MigrationRecommended,
                        "migrationrequired" => SchemaChangeSeverity.MigrationRequired,
                        _ => SchemaChangeSeverity.NonBreaking
                    };
                }

                if (simworldMeta.TryGetProperty("deprecationMessage", out var deprecation))
                {
                    metadata.DeprecationMessage = deprecation.GetString();
                }

                if (simworldMeta.TryGetProperty("successorVersion", out var successor) &&
                    successor.ValueKind == JsonValueKind.Number)
                {
                    metadata.SuccessorVersion = successor.GetInt32();
                }
            }
        }
        catch (JsonException ex)
        {
            _logger?.LogWarning(ex, "Failed to parse metadata from schema: {EventType} v{Version}", eventType, version);
        }

        return metadata;
    }

    private static string ToPascalCase(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        // Handle snake_case and kebab-case
        var parts = name.Split(new[] { '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Select(p =>
            char.ToUpperInvariant(p[0]) + (p.Length > 1 ? p[1..].ToLowerInvariant() : "")));
    }

    private sealed class SchemaMetadata
    {
        public string SemanticVersion { get; set; } = "1.0.0";
        public DateTimeOffset ReleasedAt { get; set; } = DateTimeOffset.UtcNow;
        public SchemaChangeSeverity Severity { get; set; } = SchemaChangeSeverity.NonBreaking;
        public string? DeprecationMessage { get; set; }
        public int? SuccessorVersion { get; set; }
    }
}
