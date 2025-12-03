using System.Text.Json;
using Microsoft.Extensions.Logging;
using SimWorld.Core.Events.Versioning;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// File-based implementation of IWorldMetadataStore for persistent storage.
/// Stores metadata in JSON files within a specified directory.
/// </summary>
public sealed class FileWorldMetadataStore : IWorldMetadataStore
{
    private readonly string _basePath;
    private readonly ILogger<FileWorldMetadataStore>? _logger;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Creates a new FileWorldMetadataStore.
    /// </summary>
    /// <param name="basePath">Directory where metadata files will be stored.</param>
    /// <param name="logger">Optional logger.</param>
    public FileWorldMetadataStore(string basePath, ILogger<FileWorldMetadataStore>? logger = null)
    {
        _basePath = basePath ?? throw new ArgumentNullException(nameof(basePath));
        _logger = logger;

        // Ensure the directory exists
        if (!Directory.Exists(_basePath))
        {
            Directory.CreateDirectory(_basePath);
        }
    }

    /// <inheritdoc />
    public async Task<WorldMetadata?> GetMetadataAsync(string worldId, CancellationToken ct = default)
    {
        var filePath = GetMetadataPath(worldId);

        if (!File.Exists(filePath))
        {
            _logger?.LogDebug("Metadata file not found for world {WorldId}", worldId);
            return null;
        }

        try
        {
            var json = await File.ReadAllTextAsync(filePath, ct).ConfigureAwait(false);
            return JsonSerializer.Deserialize<WorldMetadata>(json, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to read metadata for world {WorldId}", worldId);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task SaveMetadataAsync(WorldMetadata metadata, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        var filePath = GetMetadataPath(metadata.WorldId);

        try
        {
            var json = JsonSerializer.Serialize(metadata, JsonOptions);
            await File.WriteAllTextAsync(filePath, json, ct).ConfigureAwait(false);
            _logger?.LogDebug("Saved metadata for world {WorldId}", metadata.WorldId);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to save metadata for world {WorldId}", metadata.WorldId);
            throw;
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> GetAllWorldIdsAsync(CancellationToken ct = default)
    {
        var files = Directory.GetFiles(_basePath, "*.metadata.json");
        var worldIds = files
            .Select(Path.GetFileName)
            .Where(f => f != null)
            .Select(f => f!.Replace(".metadata.json", "", StringComparison.OrdinalIgnoreCase))
            .ToList();

        return Task.FromResult<IReadOnlyList<string>>(worldIds);
    }

    private string GetMetadataPath(string worldId)
    {
        // Sanitize world ID for file system
        var safeWorldId = string.Join("_", worldId.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(_basePath, $"{safeWorldId}.metadata.json");
    }
}
