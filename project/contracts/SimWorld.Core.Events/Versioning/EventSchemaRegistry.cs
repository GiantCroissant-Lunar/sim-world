using System;
using System.Collections.Generic;
using System.Linq;

namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Registry of all event schema versions and their mappings.
/// </summary>
public sealed class EventSchemaRegistry
{
    private readonly Dictionary<string, EventSchemaInfo> _schemas = new();

    /// <summary>
    /// Registers a schema version in the registry.
    /// </summary>
    /// <param name="schema">The schema information to register.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="schema"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when a schema with the same event type and version is already registered.</exception>
    public void Register(EventSchemaInfo schema)
    {
        if (schema is null)
        {
            throw new ArgumentNullException(nameof(schema));
        }

        var key = GetKey(schema.EventType, schema.Version);

        if (_schemas.ContainsKey(key))
        {
            throw new InvalidOperationException(
                $"Schema for {schema.EventType} version {schema.Version} is already registered.");
        }

        _schemas[key] = schema;
    }

    /// <summary>
    /// Retrieves schema information for a specific event type and version.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <param name="version">The schema version.</param>
    /// <returns>The schema information, or <c>null</c> if not found.</returns>
    public EventSchemaInfo? GetSchema(string eventType, int version)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            return null;
        }

        var key = GetKey(eventType, version);
        return _schemas.TryGetValue(key, out var schema) ? schema : null;
    }

    /// <summary>
    /// Gets the latest registered version for an event type.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <returns>The latest version number, or 0 if no versions are registered.</returns>
    public int GetLatestVersion(string eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            return 0;
        }

        var versions = _schemas.Values
            .Where(s => string.Equals(s.EventType, eventType, StringComparison.Ordinal))
            .Select(s => s.Version)
            .ToList();

        return versions.Count > 0 ? versions.Max() : 0;
    }

    /// <summary>
    /// Gets all registered schema versions for an event type, ordered by version.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <returns>Ordered list of schema versions.</returns>
    public IReadOnlyList<EventSchemaInfo> GetAllVersions(string eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            return Array.Empty<EventSchemaInfo>();
        }

        return _schemas.Values
            .Where(s => string.Equals(s.EventType, eventType, StringComparison.Ordinal))
            .OrderBy(s => s.Version)
            .ToList();
    }

    /// <summary>
    /// Gets all registered event types.
    /// </summary>
    /// <returns>Distinct list of event types.</returns>
    public IReadOnlyList<string> GetEventTypes()
    {
        return _schemas.Values
            .Select(s => s.EventType)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(t => t, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Gets all registered schemas.
    /// </summary>
    /// <returns>All registered schema information.</returns>
    public IEnumerable<EventSchemaInfo> GetAllSchemas()
    {
        return _schemas.Values;
    }

    /// <summary>
    /// Gets the latest registered version for an entity collection.
    /// </summary>
    /// <param name="collectionName">The entity collection name (e.g., "species", "settlements").</param>
    /// <returns>The latest version number, or 0 if no versions are registered.</returns>
    /// <remarks>
    /// Entity schemas use the same registry as events but with collection name as the "event type".
    /// This allows unified version tracking across events and entities.
    /// </remarks>
    public int GetLatestEntityVersion(string collectionName)
    {
        return GetLatestVersion(collectionName);
    }

    /// <summary>
    /// Retrieves schema information for a specific entity collection and version.
    /// </summary>
    /// <param name="collectionName">The entity collection name.</param>
    /// <param name="version">The schema version.</param>
    /// <returns>The schema information, or <c>null</c> if not found.</returns>
    public EventSchemaInfo? GetEntitySchema(string collectionName, int version)
    {
        return GetSchema(collectionName, version);
    }

    private static string GetKey(string eventType, int version)
    {
        return $"{eventType}:{version}";
    }
}
