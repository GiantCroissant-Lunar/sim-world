using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;

namespace SimWorld.EventSourcing;

/// <summary>
/// Abstraction for persisting and querying world events used by <see cref="EventStore"/>.
/// Implementations typically live in storage plugins (e.g., ArangoDB).
/// </summary>
public interface IEventStoreRepository
{
    Task<WorldEvent?> GetLastEventAsync(string worldId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorldEvent>> QueryAsync(EventQuery query, CancellationToken cancellationToken = default);

    Task<WorldEvent> AppendAsync(WorldEvent @event, CancellationToken cancellationToken = default);
}

/// <summary>
/// Default implementation of <see cref="IEventStore"/> that maintains the hash chain
/// for world events using <see cref="HashComputer"/> and a backing repository.
/// </summary>
public sealed class EventStore : IEventStore
{
    private readonly IEventStoreRepository _repository;
    private readonly SemaphoreSlim _appendSemaphore = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="EventStore"/> class.
    /// </summary>
    /// <param name="repository">Backing repository used to load and persist events.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="repository"/> is <c>null</c>.</exception>
    public EventStore(IEventStoreRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    /// <inheritdoc />
    public async Task<WorldEvent> AppendEvent(WorldEvent @event, CancellationToken cancellationToken = default)
    {
        if (@event is null)
        {
            throw new ArgumentNullException(nameof(@event));
        }

        await _appendSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Retrieve last event in the same domain layer to determine previous hash
            string? previousHash = null;
            if (!string.IsNullOrWhiteSpace(@event.DomainLayer))
            {
                var lastInDomainQuery = new EventQuery
                {
                    WorldId = @event.WorldId,
                    FromTick = null,
                    ToTick = null,
                    DomainLayer = @event.DomainLayer,
                    EntityType = null,
                    EntityId = null,
                    EventTypes = null
                };

                var domainEvents = await _repository.QueryAsync(lastInDomainQuery, cancellationToken).ConfigureAwait(false);
                previousHash = domainEvents
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .FirstOrDefault()
                    ?.Hash;
            }
            else
            {
                var last = await _repository.GetLastEventAsync(@event.WorldId, cancellationToken).ConfigureAwait(false);
                previousHash = last?.Hash;
            }

            // Set previous hash and compute new hash
            var eventWithPrevious = @event with { PreviousHash = previousHash };
            var hash = HashComputer.ComputeHash(eventWithPrevious, previousHash);
            var finalEvent = eventWithPrevious with { Hash = hash };

            // Persist and return
            return await _repository.AppendAsync(finalEvent, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _appendSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public Task<WorldEvent?> GetLastEvent(string worldId, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        return _repository.GetLastEventAsync(worldId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<WorldEvent>> QueryEvents(EventQuery query, CancellationToken cancellationToken = default)
    {
        if (query is null)
        {
            throw new ArgumentNullException(nameof(query));
        }

        return _repository.QueryAsync(query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HashChainVerificationResult> VerifyIntegrity(string worldId, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        var query = new EventQuery
        {
            WorldId = worldId,
            FromTick = null,
            ToTick = null,
            DomainLayer = null,
            EntityType = null,
            EntityId = null,
            EventTypes = null
        };

        var events = await _repository.QueryAsync(query, cancellationToken).ConfigureAwait(false);

        if (events.Count == 0)
        {
            return new HashChainVerificationResult
            {
                WorldId = worldId,
                IsValid = true,
                EventsChecked = 0,
                FirstCorruptedEventId = null,
                FirstCorruptedEventIndex = null,
                Message = null
            };
        }

        var eventsChecked = 0L;
        foreach (var domainEvents in events.GroupBy(e => e.DomainLayer, StringComparer.Ordinal)
                     .OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var domainLayer = domainEvents.Key;
            if (string.IsNullOrWhiteSpace(domainLayer))
            {
                return new HashChainVerificationResult
                {
                    WorldId = worldId,
                    IsValid = false,
                    EventsChecked = eventsChecked,
                    FirstCorruptedEventId = null,
                    FirstCorruptedEventIndex = null,
                    Message = "Cannot verify hash chain: event has no domain layer."
                };
            }

            var ordered = domainEvents
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList();

            var result = HashChainVerifier.Verify(ordered, worldId, domainLayer);
            eventsChecked += result.EventsChecked;

            if (!result.IsValid)
            {
                return new HashChainVerificationResult
                {
                    WorldId = worldId,
                    IsValid = false,
                    EventsChecked = eventsChecked,
                    FirstCorruptedEventId = result.FirstCorruptedEventId,
                    FirstCorruptedEventIndex = result.FirstCorruptedEventIndex,
                    Message = result.Message
                };
            }
        }

        return new HashChainVerificationResult
        {
            WorldId = worldId,
            IsValid = true,
            EventsChecked = events.Count,
            FirstCorruptedEventId = null,
            FirstCorruptedEventIndex = null,
            Message = null
        };
    }
}
