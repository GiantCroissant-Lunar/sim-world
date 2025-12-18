using System;
using System.Collections.Generic;
using System.Text.Json;
using SimWorld.Abstractions;

namespace SimWorld.EventSourcing;

/// <summary>
/// Base class for event-sourced aggregates that track pending domain events
/// and apply them to in-memory state.
/// </summary>
public abstract class EventSourcedAggregate
{
    private readonly List<WorldEvent> _pendingEvents = new();

    /// <summary>
    /// Gets the identifier of the world this aggregate belongs to.
    /// </summary>
    public string WorldId { get; protected set; } = string.Empty;

    /// <summary>
    /// Gets the identifier of this aggregate instance within its world.
    /// </summary>
    public string Id { get; protected set; } = string.Empty;

    /// <summary>
    /// Gets the events that have been raised but not yet persisted.
    /// </summary>
    public IReadOnlyList<WorldEvent> PendingEvents => _pendingEvents.AsReadOnly();

    /// <summary>
    /// Clears all staged pending events without applying any additional
    /// changes to in-memory state.
    /// </summary>
    public void ClearPendingEvents()
    {
        _pendingEvents.Clear();
    }

    /// <summary>
    /// Raises a new domain event, staging it for persistence and applying
    /// it to the current in-memory state via <see cref="ApplyEvent"/>.
    /// </summary>
    /// <param name="evt">The event to raise.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="evt"/> is <c>null</c>.</exception>
#pragma warning disable CA1030 // Consider making 'RaiseEvent' an event
    protected void RaiseEvent(WorldEvent evt)
    {
        if (evt is null)
        {
            throw new ArgumentNullException(nameof(evt));
        }

        _pendingEvents.Add(evt);
        ApplyEvent(evt);
    }

    /// <summary>
    /// Applies the specified event to the aggregate's in-memory state.
    /// Implementations should be pure state transitions without side effects
    /// such as I/O or additional event emission.
    /// </summary>
    /// <param name="evt">The event to apply.</param>
    protected abstract void ApplyEvent(WorldEvent evt);
}
