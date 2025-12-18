namespace SimWorld.Storage.Provider.RocksDb.Infrastructure;

/// <summary>
/// Configuration options for the embedded storage provider.
/// </summary>
public sealed class EmbeddedStorageOptions
{
    /// <summary>
    /// Base directory for world data. Supports {worldId} placeholder.
    /// Default: "data/worlds/{worldId}"
    /// </summary>
    public string BasePath { get; set; } = "data/worlds/{worldId}";

    /// <summary>
    /// Subdirectory for graph data within the world directory.
    /// </summary>
    public string GraphsSubdirectory { get; set; } = "graphs";

    /// <summary>
    /// Subdirectory for event data within the world directory.
    /// </summary>
    public string EventsSubdirectory { get; set; } = "events";

    /// <summary>
    /// Maximum database size in bytes (default 10GB).
    /// </summary>
    public long MaxDatabaseSize { get; set; } = 10L * 1024 * 1024 * 1024;

    /// <summary>
    /// Get the resolved base path for a specific world.
    /// </summary>
    /// <param name="worldId">World identifier.</param>
    /// <returns>Resolved path.</returns>
    public string GetWorldPath(string worldId)
    {
        return BasePath.Replace("{worldId}", worldId);
    }

    /// <summary>
    /// Get the graphs directory path for a specific world.
    /// </summary>
    /// <param name="worldId">World identifier.</param>
    /// <returns>Resolved path.</returns>
    public string GetGraphsPath(string worldId)
    {
        return Path.Combine(GetWorldPath(worldId), GraphsSubdirectory);
    }

    /// <summary>
    /// Get the events directory path for a specific world.
    /// </summary>
    /// <param name="worldId">World identifier.</param>
    /// <returns>Resolved path.</returns>
    public string GetEventsPath(string worldId)
    {
        return Path.Combine(GetWorldPath(worldId), EventsSubdirectory);
    }
}
