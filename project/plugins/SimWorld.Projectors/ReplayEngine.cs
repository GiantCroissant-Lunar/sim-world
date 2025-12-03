using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;

namespace SimWorld.Projectors;

/// <summary>
/// Replays world events from an <see cref="IEventStore"/> into one or more
/// <see cref="IProjector"/> instances to rebuild materialized state.
/// </summary>
public sealed class ReplayEngine
{
    private readonly IEventStore _eventStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReplayEngine"/> class.
    /// </summary>
    /// <param name="eventStore">The event store used to load events.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="eventStore"/> is <c>null</c>.</exception>
    public ReplayEngine(IEventStore eventStore)
    {
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
    }

    /// <summary>
    /// Rebuilds state for a single projector by loading all events for the
    /// specified world and applying them in order.
    /// </summary>
    /// <param name="worldId">Identifier of the world whose events should be replayed.</param>
    /// <param name="projector">The projector that will receive the events.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="worldId"/> or <paramref name="projector"/> is <c>null</c>.
    /// </exception>
    public Task RebuildAsync(string worldId, IProjector projector, CancellationToken cancellationToken = default)
    {
        // Delegate to the range-based overload with an unbounded tick range.
        return RebuildAsync(worldId, fromTick: null, toTick: null, projector, cancellationToken);
    }

    /// <summary>
    /// Rebuilds state for the specified projectors by loading all events for the
    /// given world and applying them in order to each projector.
    /// </summary>
    /// <param name="worldId">Identifier of the world whose events should be replayed.</param>
    /// <param name="projectors">The projectors that will receive the events.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="worldId"/> or <paramref name="projectors"/> is <c>null</c>.
    /// </exception>
    public Task RebuildAsync(string worldId, IReadOnlyList<IProjector> projectors, CancellationToken cancellationToken = default)
    {
        // Delegate to the range-based overload with an unbounded tick range.
        return RebuildAsync(worldId, fromTick: null, toTick: null, projectors, cancellationToken);
    }

    /// <summary>
    /// Rebuilds state for a single projector by loading events for the specified
    /// world within the given tick range and applying them in order.
    /// </summary>
    /// <param name="worldId">Identifier of the world whose events should be replayed.</param>
    /// <param name="fromTick">Inclusive lower bound for event tick, or <c>null</c> for the first event.</param>
    /// <param name="toTick">Inclusive upper bound for event tick, or <c>null</c> for the latest event.</param>
    /// <param name="projector">The projector that will receive the events.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="worldId"/> or <paramref name="projector"/> is <c>null</c>.
    /// </exception>
    public Task RebuildAsync(string worldId, long? fromTick, long? toTick, IProjector projector, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (projector is null)
        {
            throw new ArgumentNullException(nameof(projector));
        }

        return RebuildAsync(worldId, fromTick, toTick, new[] { projector }, cancellationToken);
    }

    /// <summary>
    /// Rebuilds state for the specified projectors by loading events for the
    /// given world within the provided tick range and applying them in order.
    /// </summary>
    /// <param name="worldId">Identifier of the world whose events should be replayed.</param>
    /// <param name="fromTick">Inclusive lower bound for event tick, or <c>null</c> for the first event.</param>
    /// <param name="toTick">Inclusive upper bound for event tick, or <c>null</c> for the latest event.</param>
    /// <param name="projectors">The projectors that will receive the events.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="worldId"/> or <paramref name="projectors"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when both <paramref name="fromTick"/> and <paramref name="toTick"/> are specified
    /// and <paramref name="fromTick"/> is greater than <paramref name="toTick"/>.
    /// </exception>
    public async Task RebuildAsync(string worldId, long? fromTick, long? toTick, IReadOnlyList<IProjector> projectors, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (projectors is null)
        {
            throw new ArgumentNullException(nameof(projectors));
        }

        if (projectors.Count == 0)
        {
            return;
        }

        if (fromTick.HasValue && toTick.HasValue && fromTick.Value > toTick.Value)
        {
            throw new ArgumentException("fromTick must be less than or equal to toTick when both are specified.", nameof(fromTick));
        }

        var query = new EventQuery
        {
            WorldId = worldId,
            FromTick = fromTick,
            ToTick = toTick,
            DomainLayer = null,
            EntityType = null,
            EntityId = null,
            EventTypes = null
        };

        var events = await _eventStore.QueryEvents(query, cancellationToken).ConfigureAwait(false);

        foreach (var evt in events)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var projector in projectors)
            {
                projector.Apply(evt);
            }
        }
    }
}
