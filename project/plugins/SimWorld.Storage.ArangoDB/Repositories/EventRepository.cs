using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// ArangoDB-backed implementation of <see cref="IEventStoreRepository"/> that
/// persists <see cref="WorldEvent"/> documents in the <c>events</c> collection
/// using <see cref="ArangoWorldEventDocument"/> as the stored representation.
/// </summary>
public sealed class EventRepository : IEventStoreRepository
{
    private readonly ArangoDbContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventRepository"/> class.
    /// </summary>
    /// <param name="context">The ArangoDB context providing database connections.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is <c>null</c>.</exception>
    public EventRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private static ArangoWorldEventDocument ToDocument(WorldEvent @event)
    {
        return new ArangoWorldEventDocument
        {
            Id = @event.Id,
            WorldId = @event.WorldId,
            SchemaVersion = @event.SchemaVersion,
            Tick = @event.Tick,
            RecordedAt = @event.RecordedAt,
            EventType = @event.EventType,
            DomainLayer = @event.DomainLayer,
            EntityType = @event.EntityType,
            EntityId = @event.EntityId,
            Payload = @event.Payload.RootElement.GetRawText(),
            PreviousHash = @event.PreviousHash,
            Hash = @event.Hash,
            CausalEventId = @event.CausalEventId,
            CausalChainId = @event.CausalChainId,
            Description = @event.Description,
            SignificanceScore = @event.SignificanceScore
        };
    }

    private static WorldEvent ToDomain(ArangoWorldEventDocument document)
    {
        return new WorldEvent
        {
            Id = document.Id,
            WorldId = document.WorldId,
            SchemaVersion = document.SchemaVersion,
            Tick = document.Tick,
            RecordedAt = document.RecordedAt,
            EventType = document.EventType,
            DomainLayer = document.DomainLayer,
            EntityType = document.EntityType,
            EntityId = document.EntityId,
            Payload = JsonDocument.Parse(document.Payload),
            PreviousHash = document.PreviousHash,
            Hash = document.Hash,
            CausalEventId = document.CausalEventId,
            CausalChainId = document.CausalChainId,
            Description = document.Description,
            SignificanceScore = document.SignificanceScore
        };
    }

    /// <inheritdoc />
    public Task<WorldEvent> AppendAsync(WorldEvent @event, CancellationToken cancellationToken = default)
    {
        if (@event is null)
        {
            throw new ArgumentNullException(nameof(@event));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            var document = ToDocument(@event);
            db.Insert<ArangoWorldEventDocument>(document);

            return @event;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<WorldEvent?> GetLastEventAsync(string worldId, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        return Task.Run<WorldEvent?>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var query = db.Query<ArangoWorldEventDocument>()
                .Where(e => e.WorldId == worldId)
                .OrderByDescending(e => e.Tick)
                .ThenByDescending(e => e.RecordedAt);

            var document = query.FirstOrDefault();
            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<WorldEvent>> QueryAsync(EventQuery query, CancellationToken cancellationToken = default)
    {
        if (query is null)
        {
            throw new ArgumentNullException(nameof(query));
        }

        return Task.Run<IReadOnlyList<WorldEvent>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            IQueryable<ArangoWorldEventDocument> q = db.Query<ArangoWorldEventDocument>();

            q = q.Where(e => e.WorldId == query.WorldId);

            if (query.FromTick.HasValue)
            {
                var from = query.FromTick.Value;
                q = q.Where(e => e.Tick >= from);
            }

            if (query.ToTick.HasValue)
            {
                var to = query.ToTick.Value;
                q = q.Where(e => e.Tick <= to);
            }

            if (!string.IsNullOrWhiteSpace(query.DomainLayer))
            {
                q = q.Where(e => e.DomainLayer == query.DomainLayer);
            }

            if (!string.IsNullOrWhiteSpace(query.EntityType))
            {
                q = q.Where(e => e.EntityType == query.EntityType);
            }

            if (!string.IsNullOrWhiteSpace(query.EntityId))
            {
                q = q.Where(e => e.EntityId == query.EntityId);
            }

            if (query.EventTypes is { Count: > 0 })
            {
                var types = query.EventTypes;
                q = q.Where(e => types.Contains(e.EventType));
            }

            q = q.OrderBy(e => e.Tick).ThenBy(e => e.RecordedAt);

            var documents = q.ToList();
            var result = new List<WorldEvent>(documents.Count);
            foreach (var document in documents)
            {
                result.Add(ToDomain(document));
            }

            return (IReadOnlyList<WorldEvent>)result;
        }, cancellationToken);
    }
}
