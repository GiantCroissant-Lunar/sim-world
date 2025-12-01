using System.Collections.Generic;

namespace SimWorld.Abstractions;

/// <summary>
/// Describes filters for querying world events from an <see cref="IEventStore"/>.
/// </summary>
public sealed class EventQuery
{
    /// <summary>
    /// Identifier of the world to query events for.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Inclusive lower bound for event tick, or <c>null</c> to start from the first event.
    /// </summary>
    public long? FromTick { get; init; }

    /// <summary>
    /// Inclusive upper bound for event tick, or <c>null</c> to query until the latest event.
    /// </summary>
    public long? ToTick { get; init; }

    /// <summary>
    /// Optional domain layer filter (for example, "World", "Geology", "Language").
    /// </summary>
    public string? DomainLayer { get; init; }

    /// <summary>
    /// Optional entity type filter (for example, "World", "Language", "Species").
    /// </summary>
    public string? EntityType { get; init; }

    /// <summary>
    /// Optional entity identifier filter.
    /// </summary>
    public string? EntityId { get; init; }

    /// <summary>
    /// Optional set of event types to include. If <c>null</c>, all event types are returned.
    /// </summary>
    public IReadOnlyCollection<string>? EventTypes { get; init; }
}
