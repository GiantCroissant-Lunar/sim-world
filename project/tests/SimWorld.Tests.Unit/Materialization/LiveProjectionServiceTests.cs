using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Infrastructure.Materialization;
using SimWorld.Time;
using Xunit;
using StorageEventStore = SimWorld.Storage.IEventStore;

namespace SimWorld.Tests.Unit.Materialization;

public sealed class LiveProjectionServiceTests
{
    private static WorldEvent CreateEvent(string worldId, long tick, string eventType, string domainLayer)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = domainLayer,
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_" + tick,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };
    }

    [Fact]
    public async Task ProcessEventAsync_RoutesEventToMatchingProjectorsOnly()
    {
        var worldId = "world_routing";
        var evt = CreateEvent(worldId, 1, "EventA", domainLayer: "World");

        var projectorA = new FakeProjector("World", new[] { "EventA" });
        var projectorB = new FakeProjector("World", new[] { "EventB" });

        var service = new LiveProjectionService(
            new NoopEventStore(),
            new[] { projectorA, projectorB },
            (id, tick) => new FakeProjectionContext(id, tick));

        await service.ProcessEventAsync(evt);

        Assert.Single(projectorA.AppliedEvents);
        Assert.Equal(evt, projectorA.AppliedEvents[0]);
        Assert.Empty(projectorB.AppliedEvents);
    }

    [Fact]
    public async Task ProcessEventAsync_ExecutesProjectorsInLayerOrder()
    {
        var worldId = "world_layer_order";
        var evt = CreateEvent(worldId, 1, "EventX", domainLayer: "World");

        var callOrder = new List<string>();

        var projectorLanguage = new FakeProjector("Language", new[] { "EventX" }, callOrder, "Language");
        var projectorWorld = new FakeProjector("World", new[] { "EventX" }, callOrder, "World");

        var service = new LiveProjectionService(
            new NoopEventStore(),
            // Intentionally reversed registration order to validate sorting
            new[] { projectorLanguage, projectorWorld },
            (id, tick) => new FakeProjectionContext(id, tick));

        await service.ProcessEventAsync(evt);

        Assert.Equal(new[] { "World", "Language" }, callOrder);
    }

    [Fact]
    public async Task ProcessEventAsync_WritesCheckpointWhenConfigured()
    {
        var worldId = "world_checkpoint";
        var evt = CreateEvent(worldId, 42, "EventA", domainLayer: "World");

        var projector = new FakeProjector("World", new[] { "EventA" });
        var checkpoints = new List<ProjectionCheckpoint>();

        var service = new LiveProjectionService(
            new NoopEventStore(),
            new[] { projector },
            (id, tick) => new FakeProjectionContext(id, tick),
            checkpointWriter: (cp, ct) =>
            {
                checkpoints.Add(cp);
                return Task.CompletedTask;
            });

        await service.ProcessEventAsync(evt);

        Assert.Single(checkpoints);
        var checkpoint = checkpoints[0];
        Assert.Equal(projector.GetType().Name, checkpoint.ProjectorId);
        Assert.Equal(worldId, checkpoint.WorldId);
        Assert.Equal(CanonicalTick.FromLong(evt.Tick), checkpoint.LastProcessedTick);
        Assert.Equal(evt.Hash, checkpoint.LastProcessedEventHash);
    }

    [Fact]
    public async Task ProcessEventAsync_InvokesErrorHandlerAndContinues_WhenProjectorThrows()
    {
        var worldId = "world_errors";
        var evt = CreateEvent(worldId, 1, "EventA", domainLayer: "World");

        var failingProjector = new ThrowingProjector("World", new[] { "EventA" });
        var succeedingProjector = new FakeProjector("World", new[] { "EventA" });

        var errors = new List<(Exception ex, WorldEvent evt, IEventProjector projector)>();

        var service = new LiveProjectionService(
            new NoopEventStore(),
            new IEventProjector[] { failingProjector, succeedingProjector },
            (id, tick) => new FakeProjectionContext(id, tick),
            checkpointWriter: null,
            errorHandler: (ex, e, p, ct) =>
            {
                errors.Add((ex, e, p));
                return Task.CompletedTask;
            });

        await service.ProcessEventAsync(evt);

        Assert.Single(errors);
        Assert.Same(failingProjector, errors[0].projector);
        Assert.Equal(evt, errors[0].evt);

        Assert.Single(succeedingProjector.AppliedEvents);
    }

    [Fact]
    public async Task CatchUpFromAsync_ReplaysEventsFromStoreStartingAtFromTick()
    {
        var worldId = "world_catchup";
        var events = new List<WorldEvent>
        {
            CreateEvent(worldId, 1, "EventA", domainLayer: "World"),
            CreateEvent(worldId, 2, "EventA", domainLayer: "World"),
            CreateEvent(worldId, 3, "EventA", domainLayer: "World")
        };

        var projector = new FakeProjector("World", new[] { "EventA" });
        var store = new InMemoryEventStore(events);

        var service = new LiveProjectionService(
            store,
            new[] { projector },
            (id, tick) => new FakeProjectionContext(id, tick));

        await service.CatchUpFromAsync(worldId, CanonicalTick.FromLong(2));

        Assert.Equal(2, projector.AppliedEvents.Count);
        Assert.Equal(2, projector.AppliedEvents[0].Tick);
        Assert.Equal(3, projector.AppliedEvents[1].Tick);
    }

    // --- Test fakes ---

    private sealed class FakeProjectionContext : IProjectionContext
    {
        public string WorldId { get; }
        public CanonicalTick CurrentTick { get; }

        public FakeProjectionContext(string worldId, CanonicalTick currentTick)
        {
            WorldId = worldId;
            CurrentTick = currentTick;
        }

        public Task<T?> GetAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<T?>(default);
        }

        public Task UpsertAsync<T>(string collection, T document, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task DeleteAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeProjector : IEventProjector
    {
        private readonly IReadOnlySet<string> _handledEventTypes;
        private readonly List<string>? _callOrder;
        private readonly string _callLabel;

        public IReadOnlySet<string> HandledEventTypes => _handledEventTypes;
        public string DomainLayer { get; }

        public List<WorldEvent> AppliedEvents { get; } = new();

        public FakeProjector(string domainLayer, IEnumerable<string> handledEventTypes, List<string>? callOrder = null, string? callLabel = null)
        {
            DomainLayer = domainLayer;
            _handledEventTypes = new HashSet<string>(handledEventTypes ?? Array.Empty<string>(), StringComparer.Ordinal);
            _callOrder = callOrder;
            _callLabel = callLabel ?? domainLayer;
        }

        public Task ApplyAsync(WorldEvent evt, IProjectionContext context, CancellationToken cancellationToken = default)
        {
            AppliedEvents.Add(evt);
            _callOrder?.Add(_callLabel);
            return Task.CompletedTask;
        }

        public Task RebuildAsync(IAsyncEnumerable<WorldEvent> events, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class ThrowingProjector : IEventProjector
    {
        private readonly IReadOnlySet<string> _handledEventTypes;

        public IReadOnlySet<string> HandledEventTypes => _handledEventTypes;
        public string DomainLayer { get; }

        public ThrowingProjector(string domainLayer, IEnumerable<string> handledEventTypes)
        {
            DomainLayer = domainLayer;
            _handledEventTypes = new HashSet<string>(handledEventTypes ?? Array.Empty<string>(), StringComparer.Ordinal);
        }

        public Task ApplyAsync(WorldEvent evt, IProjectionContext context, CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("Projector failure for testing.");
        }

        public Task RebuildAsync(IAsyncEnumerable<WorldEvent> events, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
    private sealed class NoopEventStore : StorageEventStore
    {
        public Task<WorldEvent> AppendAsync(
            string worldId,
            string eventType,
            string domainLayer,
            string entityType,
            string entityId,
            JsonDocument payload,
            long tick,
            string? causalEventId = null,
            string? causalChainId = null,
            string? description = null,
            int? significanceScore = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<WorldEvent>> GetEventsAsync(
            string worldId,
            long? fromTick = null,
            long? toTick = null,
            string? domainLayer = null,
            string? entityType = null,
            string? entityId = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<WorldEvent>>(Array.Empty<WorldEvent>());
        }

        public Task<WorldEvent?> GetLatestEventAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<bool> VerifyChainAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(string worldId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<SimWorld.Storage.DomainHead>> GetDomainHeadsAsync(string worldId, long canonicalTick, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<string> ComputeWorldHashAsync(string worldId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<WorldEvent> CreateGenesisAsync(
            string worldId,
            ulong seed,
            JsonDocument parameters,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class InMemoryEventStore : StorageEventStore
    {
        private readonly List<WorldEvent> _events;

        public InMemoryEventStore(IEnumerable<WorldEvent> events)
        {
            _events = new List<WorldEvent>(events ?? Array.Empty<WorldEvent>());
        }

        public Task<WorldEvent> AppendAsync(
            string worldId,
            string eventType,
            string domainLayer,
            string entityType,
            string entityId,
            JsonDocument payload,
            long tick,
            string? causalEventId = null,
            string? causalChainId = null,
            string? description = null,
            int? significanceScore = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<WorldEvent>> GetEventsAsync(
            string worldId,
            long? fromTick = null,
            long? toTick = null,
            string? domainLayer = null,
            string? entityType = null,
            string? entityId = null,
            CancellationToken cancellationToken = default)
        {
            var filtered = _events
                .FindAll(e => string.Equals(e.WorldId, worldId, StringComparison.Ordinal)
                              && (!fromTick.HasValue || e.Tick >= fromTick.Value)
                              && (!toTick.HasValue || e.Tick <= toTick.Value));

            filtered.Sort((a, b) =>
            {
                var tickCompare = a.Tick.CompareTo(b.Tick);
                if (tickCompare != 0)
                {
                    return tickCompare;
                }

                return a.RecordedAt.CompareTo(b.RecordedAt);
            });

            return Task.FromResult<IReadOnlyList<WorldEvent>>(filtered);
        }

        public Task<WorldEvent?> GetLatestEventAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<bool> VerifyChainAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(string worldId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<SimWorld.Storage.DomainHead>> GetDomainHeadsAsync(string worldId, long canonicalTick, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<string> ComputeWorldHashAsync(string worldId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<WorldEvent> CreateGenesisAsync(
            string worldId,
            ulong seed,
            JsonDocument parameters,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
}
