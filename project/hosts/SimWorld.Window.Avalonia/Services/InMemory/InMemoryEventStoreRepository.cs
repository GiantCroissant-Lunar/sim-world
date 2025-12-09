using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;

namespace SimWorld.Window.Avalonia.Services.InMemory;

/// <summary>
/// In-memory implementation of <see cref="IEventStoreRepository"/> for development/testing.
/// </summary>
public sealed class InMemoryEventStoreRepository : IEventStoreRepository
{
    private readonly List<WorldEvent> _events = new();
    private readonly object _lock = new();

    public Task<WorldEvent?> GetLastEventAsync(string worldId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var last = _events.LastOrDefault(e => e.WorldId == worldId);
            return Task.FromResult<WorldEvent?>(last);
        }
    }

    public Task<IReadOnlyList<WorldEvent>> QueryAsync(EventQuery query, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var results = _events.AsEnumerable();

            if (!string.IsNullOrEmpty(query.WorldId) && query.WorldId != "*")
            {
                results = results.Where(e => e.WorldId == query.WorldId);
            }

            if (query.FromTick.HasValue)
            {
                results = results.Where(e => e.Tick >= query.FromTick.Value);
            }

            if (query.ToTick.HasValue)
            {
                results = results.Where(e => e.Tick <= query.ToTick.Value);
            }

            if (!string.IsNullOrEmpty(query.DomainLayer))
            {
                results = results.Where(e => e.DomainLayer == query.DomainLayer);
            }

            if (!string.IsNullOrEmpty(query.EntityType))
            {
                results = results.Where(e => e.EntityType == query.EntityType);
            }

            if (!string.IsNullOrEmpty(query.EntityId))
            {
                results = results.Where(e => e.EntityId == query.EntityId);
            }

            if (query.EventTypes is { Count: > 0 })
            {
                results = results.Where(e => query.EventTypes.Contains(e.EventType));
            }

            var list = results
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList()
                .AsReadOnly();

            return Task.FromResult<IReadOnlyList<WorldEvent>>(list);
        }
    }

    public Task<WorldEvent> AppendAsync(WorldEvent @event, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _events.Add(@event);
            return Task.FromResult(@event);
        }
    }

    /// <summary>
    /// Gets all stored events (for debugging/inspection).
    /// </summary>
    public IReadOnlyList<WorldEvent> Events
    {
        get
        {
            lock (_lock)
            {
                return _events.ToList().AsReadOnly();
            }
        }
    }

    /// <summary>
    /// Clears all events.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _events.Clear();
        }
    }
}
