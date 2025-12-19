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

namespace SimWorld.Tests.Unit.Materialization;

public sealed class BatchProjectorTests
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
    public async Task ApplyBatchAsync_RoutesEventsToMatchingProjectorsInTickOrder()
    {
        var worldId = "world_batch_routing";

        var events = new List<WorldEvent>
        {
            CreateEvent(worldId, 3, "EventA", "World"),
            CreateEvent(worldId, 1, "EventA", "World"),
            CreateEvent(worldId, 2, "EventB", "World"),
        };

        var projectorA = new RecordingProjectorA("World", new[] { "EventA" });
        var projectorB = new RecordingProjectorB("World", new[] { "EventB" });

        var batchProjector = new BatchProjector(new IEventProjector[] { projectorA, projectorB });
        var context = new DummyProjectionContext(worldId, CanonicalTick.FromLong(0));

        await batchProjector.ApplyBatchAsync(events, context);

        Assert.Equal(new long[] { 1, 3 }, projectorA.AppliedTicks);
        Assert.Equal(new long[] { 2 }, projectorB.AppliedTicks);
    }

    [Fact]
    public async Task ApplyBatchAsync_WritesCheckpointsForProjectorsThatHandledEvents()
    {
        var worldId = "world_batch_checkpoints";

        var events = new List<WorldEvent>
        {
            CreateEvent(worldId, 1, "EventA", "World"),
            CreateEvent(worldId, 2, "EventB", "World"),
            CreateEvent(worldId, 3, "EventA", "World"),
        };

        var projectorA = new RecordingProjectorA("World", new[] { "EventA" });
        var projectorB = new RecordingProjectorB("World", new[] { "EventB" });

        var checkpoints = new List<ProjectionCheckpoint>();

        var batchProjector = new BatchProjector(
            new IEventProjector[] { projectorA, projectorB },
            (cp, ct) =>
            {
                checkpoints.Add(cp);
                return Task.CompletedTask;
            });

        var context = new DummyProjectionContext(worldId, CanonicalTick.FromLong(0));

        await batchProjector.ApplyBatchAsync(events, context);

        Assert.Equal(2, checkpoints.Count);

        var checkpointA = Assert.Single(checkpoints, cp => cp.ProjectorId == projectorA.GetType().Name);
        Assert.Equal(worldId, checkpointA.WorldId);
        Assert.Equal(3, checkpointA.LastProcessedTick.Value);

        var checkpointB = Assert.Single(checkpoints, cp => cp.ProjectorId == projectorB.GetType().Name);
        Assert.Equal(worldId, checkpointB.WorldId);
        Assert.Equal(2, checkpointB.LastProcessedTick.Value);
    }

    private sealed class DummyProjectionContext : IProjectionContext
    {
        public string WorldId { get; }
        public CanonicalTick CurrentTick { get; }

        public DummyProjectionContext(string worldId, CanonicalTick currentTick)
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

    private sealed class RecordingProjectorA : IEventProjector
    {
        private readonly IReadOnlySet<string> _handledEventTypes;

        public IReadOnlySet<string> HandledEventTypes => _handledEventTypes;
        public string DomainLayer { get; }

        public List<long> AppliedTicks { get; } = new();

        public RecordingProjectorA(string domainLayer, IEnumerable<string> handledEventTypes)
        {
            DomainLayer = domainLayer;
            _handledEventTypes = new HashSet<string>(handledEventTypes ?? Array.Empty<string>(), StringComparer.Ordinal);
        }

        public Task ApplyAsync(WorldEvent evt, IProjectionContext context, CancellationToken cancellationToken = default)
        {
            AppliedTicks.Add(evt.Tick);
            return Task.CompletedTask;
        }

        public Task RebuildAsync(IAsyncEnumerable<WorldEvent> events, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class RecordingProjectorB : IEventProjector
    {
        private readonly IReadOnlySet<string> _handledEventTypes;

        public IReadOnlySet<string> HandledEventTypes => _handledEventTypes;
        public string DomainLayer { get; }

        public List<long> AppliedTicks { get; } = new();

        public RecordingProjectorB(string domainLayer, IEnumerable<string> handledEventTypes)
        {
            DomainLayer = domainLayer;
            _handledEventTypes = new HashSet<string>(handledEventTypes ?? Array.Empty<string>(), StringComparer.Ordinal);
        }

        public Task ApplyAsync(WorldEvent evt, IProjectionContext context, CancellationToken cancellationToken = default)
        {
            AppliedTicks.Add(evt.Tick);
            return Task.CompletedTask;
        }

        public Task RebuildAsync(IAsyncEnumerable<WorldEvent> events, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
}
