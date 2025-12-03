using System.Reflection;

namespace SimWorld.EventSourcing.Migration;

using SimWorld.Core.Events.Versioning;

/// <summary>
/// Default implementation of <see cref="IEventVersionProvider"/> that uses
/// the <see cref="EventSchemaRegistry"/> to determine schema versions.
/// </summary>
public sealed class EventVersionProvider : IEventVersionProvider
{
    private readonly EventSchemaRegistry _registry;
    private readonly string _applicationVersion;

    /// <summary>
    /// Creates a new EventVersionProvider.
    /// </summary>
    /// <param name="registry">The event schema registry.</param>
    /// <param name="applicationVersion">
    /// Optional override for application version. If null, uses assembly version.
    /// </param>
    public EventVersionProvider(EventSchemaRegistry registry, string? applicationVersion = null)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _applicationVersion = applicationVersion ?? GetAssemblyVersion();
    }

    /// <inheritdoc />
    public int GetCurrentVersion(string eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            return 1;
        }

        var latestVersion = _registry.GetLatestVersion(eventType);

        // If no schema is registered, default to version 1
        return latestVersion > 0 ? latestVersion : 1;
    }

    /// <inheritdoc />
    public int GetEntityVersion(string collectionName)
    {
        if (string.IsNullOrWhiteSpace(collectionName))
        {
            return 1;
        }

        var latestVersion = _registry.GetLatestEntityVersion(collectionName);

        // If no schema is registered, default to version 1
        return latestVersion > 0 ? latestVersion : 1;
    }

    /// <inheritdoc />
    public string ApplicationVersion => _applicationVersion;

    private static string GetAssemblyVersion()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        return version != null
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : "0.0.0";
    }
}
