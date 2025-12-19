using System;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// Configuration options for connecting to an ArangoDB database.
/// </summary>
public sealed class ArangoDbOptions
{
    /// <summary>
    /// Gets or sets the base URL of the ArangoDB server, for example "http://localhost:8529".
    /// </summary>
    [SuppressMessage(
        "Design",
        "CA1056:URI-like properties should not be strings",
        Justification = "Kept as string to support configuration binding and environment variables without custom converters.")]
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the database name to connect to.
    /// </summary>
    public string Database { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the username used for authentication, or <c>null</c> for anonymous access.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Gets or sets the password used for authentication, or <c>null</c> when not required.
    /// </summary>
    public string? Password { get; set; }
}

/// <summary>
/// Manages ArangoDB database connections for the Sim-World storage plugin.
/// </summary>
public sealed class ArangoDbContext : IDisposable, IAsyncDisposable
{
    private readonly ArangoDbOptions _options;
    private readonly string _settingName;
    private readonly IArangoDatabase _database;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="ArangoDbContext"/> class.
    /// </summary>
    /// <param name="options">Connection options describing how to connect to ArangoDB.</param>
    /// <param name="settingName">
    /// Optional shared setting name used by <see cref="ArangoDatabase"/>.
    /// When omitted, "simworld-default" is used.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <c>null</c>.</exception>
    public ArangoDbContext(ArangoDbOptions options, string? settingName = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));

        // Use a per-database setting identifier by default so that different
        // databases (e.g., integration tests creating temporary databases)
        // do not overwrite each other's ArangoDB.Client shared settings when
        // tests run in parallel.
        var databaseKey = string.IsNullOrWhiteSpace(options.Database)
            ? "default"
            : options.Database.Trim();

        _settingName = string.IsNullOrWhiteSpace(settingName)
            ? $"simworld-{databaseKey}"
            : settingName;

        ArangoDatabase.ChangeSetting(_settingName, s =>
        {
            s.Database = _options.Database;
            s.Url = _options.Url;
            s.Serialization.SerializeEnumAsInteger = false;

            if (!string.IsNullOrEmpty(_options.Username))
            {
                var password = _options.Password ?? string.Empty;
                s.Credential = new NetworkCredential(_options.Username, password);
                s.SystemDatabaseCredential = new NetworkCredential(_options.Username, password);
            }
        });

        _database = ArangoDatabase.CreateWithSetting(_settingName);
    }

    /// <summary>
    /// Gets the underlying <see cref="IArangoDatabase"/> instance associated with this context.
    /// </summary>
    public IArangoDatabase Database
    {
        get
        {
            ThrowIfDisposed();
            return _database;
        }
    }

    /// <summary>
    /// Creates a new <see cref="IArangoDatabase"/> instance using the configured shared setting.
    /// This can be used to open multiple logical connections that all share the same connection
    /// configuration and pooling.
    /// </summary>
    /// <returns>A new <see cref="IArangoDatabase"/> instance.</returns>
    public IArangoDatabase CreateDatabase()
    {
        ThrowIfDisposed();
        return ArangoDatabase.CreateWithSetting(_settingName);
    }

    /// <summary>
    /// Ensures that the configured database exists by attempting to create it.
    /// </summary>
    /// <returns>
    /// <c>true</c> if the database was successfully created; otherwise <c>false</c> if creation
    /// did not succeed, for example because the database already exists.
    /// </returns>
    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Best-effort database creation; callers interpret false and handle connectivity/permissions separately.")]
    public bool EnsureDatabaseCreated()
    {
        ThrowIfDisposed();

        try
        {
            // Reuse the configured shared setting (including credentials) to
            // create the database from the ArangoDB system context.
            using var db = ArangoDatabase.CreateWithSetting(_settingName);
            db.CreateDatabase(_options.Database);
            return true;
        }
        catch
        {
            // If database already exists or the server rejects creation, treat this as
            // "not created" and allow callers or integration tests to decide how to
            // handle the situation.
            return false;
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(ArangoDbContext));
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_database is IDisposable disposable)
        {
            disposable.Dispose();
        }

        _disposed = true;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
