using System;
using System.Collections.Generic;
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
            // Retrieve last event to determine previous hash
            var last = await _repository.GetLastEventAsync(@event.WorldId, cancellationToken).ConfigureAwait(false);
            var previousHash = last?.Hash;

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
        return HashChainVerifier.Verify(events, worldId);
    }
}
