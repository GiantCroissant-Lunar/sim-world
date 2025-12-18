namespace SimWorld.Storage.Provider.RocksDb.Infrastructure;

/// <summary>
/// Storage profile names for sim-world.
/// See RFC-026 §8 for profile definitions.
/// </summary>
public static class StorageProfiles
{
    /// <summary>
    /// Embedded profile: LiteDB documents + LMDB/RocksDB graphs + LMDB/RocksDB events.
    /// Default for local development - no external services required.
    /// </summary>
    public const string Embedded = "Embedded";

    /// <summary>
    /// Legacy ArangoDB profile: ArangoDB for documents, graphs, and events.
    /// Used for production or when ArangoDB is available.
    /// </summary>
    public const string LegacyArango = "LegacyArango";

    /// <summary>
    /// Hybrid profile: LiteDB documents + LMDB/RocksDB graphs + ArangoDB events.
    /// Useful during migration - embedded traversal with authoritative event store.
    /// </summary>
    public const string Hybrid = "Hybrid";

    /// <summary>
    /// InMemory profile: All in-memory stores for testing.
    /// </summary>
    public const string InMemory = "InMemory";
}

/// <summary>
/// Provider identifiers for storage configuration.
/// </summary>
public static class StorageProviders
{
    public const string LiteDB = "LiteDB";
    public const string RocksDb = "RocksDb";
    public const string ArangoDB = "ArangoDB";
    public const string InMemory = "InMemory";
}

/// <summary>
/// Configuration options for storage profile selection.
/// Binds to "SimWorld:Storage" configuration section.
/// </summary>
public sealed class StorageProfileOptions
{
    /// <summary>
    /// Storage profile name. Defaults to "Embedded".
    /// Valid values: Embedded, LegacyArango, Hybrid, InMemory
    /// </summary>
    public string Profile { get; set; } = StorageProfiles.Embedded;

    /// <summary>
    /// Base data directory. Supports {worldId} placeholder.
    /// Default: "data/worlds/{worldId}"
    /// </summary>
    public string BasePath { get; set; } = "data/worlds/{worldId}";

    /// <summary>
    /// Document store configuration (overrides profile default).
    /// </summary>
    public ProviderOptions? Documents { get; set; }

    /// <summary>
    /// Graph store configuration (overrides profile default).
    /// </summary>
    public ProviderOptions? Graphs { get; set; }

    /// <summary>
    /// Event store configuration (overrides profile default).
    /// </summary>
    public ProviderOptions? Events { get; set; }

    /// <summary>
    /// Maximum database size for embedded providers (bytes).
    /// Default: 10GB
    /// </summary>
    public long MaxDatabaseSize { get; set; } = 10L * 1024 * 1024 * 1024;

    /// <summary>
    /// Gets the effective document provider based on profile and overrides.
    /// </summary>
    public string GetDocumentProvider() =>
        Documents?.Provider ?? GetProfileDefault(Profile, "Documents");

    /// <summary>
    /// Gets the effective graph provider based on profile and overrides.
    /// </summary>
    public string GetGraphProvider() =>
        Graphs?.Provider ?? GetProfileDefault(Profile, "Graphs");

    /// <summary>
    /// Gets the effective event provider based on profile and overrides.
    /// </summary>
    public string GetEventProvider() =>
        Events?.Provider ?? GetProfileDefault(Profile, "Events");

    private static string GetProfileDefault(string profile, string surface) => profile switch
    {
        StorageProfiles.Embedded => surface switch
        {
            "Documents" => StorageProviders.LiteDB,
            "Graphs" => StorageProviders.RocksDb,
            "Events" => StorageProviders.RocksDb,
            _ => StorageProviders.InMemory
        },
        StorageProfiles.LegacyArango => surface switch
        {
            "Documents" => StorageProviders.LiteDB, // Or ArangoDB if available
            "Graphs" => StorageProviders.ArangoDB,
            "Events" => StorageProviders.ArangoDB,
            _ => StorageProviders.ArangoDB
        },
        StorageProfiles.Hybrid => surface switch
        {
            "Documents" => StorageProviders.LiteDB,
            "Graphs" => StorageProviders.RocksDb,
            "Events" => StorageProviders.ArangoDB,
            _ => StorageProviders.InMemory
        },
        StorageProfiles.InMemory => StorageProviders.InMemory,
        _ => StorageProviders.InMemory
    };

    /// <summary>
    /// Resolves a path template with world ID substitution.
    /// </summary>
    public string ResolvePath(string worldId, string? subPath = null)
    {
        var basePath = BasePath.Replace("{worldId}", worldId);
        return string.IsNullOrEmpty(subPath) ? basePath : Path.Combine(basePath, subPath);
    }
}

/// <summary>
/// Configuration for an individual storage provider.
/// </summary>
public sealed class ProviderOptions
{
    /// <summary>
    /// Provider name (e.g., "LiteDB", "RocksDb", "ArangoDB", "InMemory").
    /// </summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>
    /// Path template for the provider data. Supports {worldId} placeholder.
    /// </summary>
    public string? Path { get; set; }

    /// <summary>
    /// Connection string (for remote providers like ArangoDB).
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Additional provider-specific options.
    /// </summary>
    public Dictionary<string, string>? Options { get; set; }
}
