using System;
using SimWorld.Time.Primitives;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Settlement;
using SimWorld.Events.Materialization;
using SimWorld.Projectors;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Projectors;

public sealed class SettlementProjectorTests
{
    private static WorldEvent CreateEvent(
        string worldId,
        long tick,
        string eventType,
        string entityId,
        JsonDocument payload)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UnixEpoch,
            EventType = eventType,
            DomainLayer = "Settlement",
            EntityType = "Settlement",
            EntityId = entityId,
            Payload = payload,
            PreviousHash = null,
            Hash = new string('0', 64),
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };
    }

    [Fact]
    public void HandledEventTypes_contains_settlement_events()
    {
        var projector = new SettlementProjector();

        Assert.Contains("SettlementFounded", projector.HandledEventTypes);
        Assert.Contains("SettlementAbandoned", projector.HandledEventTypes);
        Assert.Contains("PopulationGrowth", projector.HandledEventTypes);
        Assert.Contains("PopulationDecline", projector.HandledEventTypes);
    }

    [Fact]
    public void DomainLayer_is_Settlement()
    {
        var projector = new SettlementProjector();

        Assert.Equal("Settlement", projector.DomainLayer);
    }

    [Fact]
    public async Task SettlementFounded_creates_settlement()
    {
        var projector = new SettlementProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        using var payload = JsonDocument.Parse(@"{
            ""name"": ""Rivendell"",
            ""regionId"": ""region_1"",
            ""founderCultureId"": ""culture_elves"",
            ""initialPopulation"": 500
        }");
        var evt = CreateEvent("world_1", 100, "SettlementFounded", "settlement_rivendell", payload);

        await projector.ApplyAsync(evt, context, CancellationToken.None);

        var settlement = await context.GetAsync<MaterializedSettlement>(
            SettlementProjector.CollectionName,
            "settlement_rivendell",
            CancellationToken.None);

        Assert.NotNull(settlement);
        Assert.Equal("settlement_rivendell", settlement.Id);
        Assert.Equal("Rivendell", settlement.Name);
        Assert.Equal("region_1", settlement.RegionId);
        Assert.Equal("culture_elves", settlement.CultureId);
        Assert.Equal(500, settlement.Population);
        Assert.Equal(SettlementStatus.Active, settlement.Status);
        Assert.Equal(SettlementType.Village, settlement.Type);
    }

    [Fact]
    public async Task SettlementFounded_classifies_as_town_for_larger_population()
    {
        var projector = new SettlementProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        using var payload = JsonDocument.Parse(@"{
            ""name"": ""Minas Tirith"",
            ""regionId"": ""region_2"",
            ""founderCultureId"": ""culture_gondor"",
            ""initialPopulation"": 5000
        }");
        var evt = CreateEvent("world_1", 100, "SettlementFounded", "settlement_minas_tirith", payload);

        await projector.ApplyAsync(evt, context, CancellationToken.None);

        var settlement = await context.GetAsync<MaterializedSettlement>(
            SettlementProjector.CollectionName,
            "settlement_minas_tirith",
            CancellationToken.None);

        Assert.NotNull(settlement);
        Assert.Equal(SettlementType.Town, settlement.Type);
    }

    [Fact]
    public async Task PopulationGrowth_updates_population()
    {
        var projector = new SettlementProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        // First create the settlement
        using var foundedPayload = JsonDocument.Parse(@"{
            ""name"": ""Rivendell"",
            ""regionId"": ""region_1"",
            ""founderCultureId"": ""culture_elves"",
            ""initialPopulation"": 500
        }");
        var foundedEvt = CreateEvent("world_1", 100, "SettlementFounded", "settlement_rivendell", foundedPayload);
        await projector.ApplyAsync(foundedEvt, context, CancellationToken.None);

        // Then apply population growth
        using var growthPayload = JsonDocument.Parse(@"{ ""newPopulation"": 750 }");
        var growthEvt = CreateEvent("world_1", 200, "PopulationGrowth", "settlement_rivendell", growthPayload);

        await projector.ApplyAsync(growthEvt, context, CancellationToken.None);

        var settlement = await context.GetAsync<MaterializedSettlement>(
            SettlementProjector.CollectionName,
            "settlement_rivendell",
            CancellationToken.None);

        Assert.NotNull(settlement);
        Assert.Equal(750, settlement.Population);
    }

    [Fact]
    public async Task SettlementAbandoned_sets_status_and_zeroes_population()
    {
        var projector = new SettlementProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        // First create the settlement
        using var foundedPayload = JsonDocument.Parse(@"{
            ""name"": ""Rivendell"",
            ""regionId"": ""region_1"",
            ""founderCultureId"": ""culture_elves"",
            ""initialPopulation"": 500
        }");
        var foundedEvt = CreateEvent("world_1", 100, "SettlementFounded", "settlement_rivendell", foundedPayload);
        await projector.ApplyAsync(foundedEvt, context, CancellationToken.None);

        // Then abandon it
        using var abandonedPayload = JsonDocument.Parse("{}");
        var abandonedEvt = CreateEvent("world_1", 500, "SettlementAbandoned", "settlement_rivendell", abandonedPayload);

        await projector.ApplyAsync(abandonedEvt, context, CancellationToken.None);

        var settlement = await context.GetAsync<MaterializedSettlement>(
            SettlementProjector.CollectionName,
            "settlement_rivendell",
            CancellationToken.None);

        Assert.NotNull(settlement);
        Assert.Equal(SettlementStatus.Abandoned, settlement.Status);
        Assert.Equal(0, settlement.Population);
        Assert.NotNull(settlement.AbandonedTick);
        Assert.Equal(500, settlement.AbandonedTick.Value.Value);
    }

    [Fact]
    public async Task ApplyAsync_throws_on_null_event()
    {
        var projector = new SettlementProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => projector.ApplyAsync(null!, context, CancellationToken.None));
    }

    [Fact]
    public async Task ApplyAsync_throws_on_null_context()
    {
        var projector = new SettlementProjector();

        using var payload = JsonDocument.Parse("{}");
        var evt = CreateEvent("world_1", 100, "SettlementFounded", "settlement_1", payload);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => projector.ApplyAsync(evt, null!, CancellationToken.None));
    }

    /// <summary>
    /// Simple in-memory projection context for testing.
    /// </summary>
    private sealed class InMemoryProjectionContext : IProjectionContext
    {
        private readonly Dictionary<string, Dictionary<string, object>> _collections = new();

        public InMemoryProjectionContext(string worldId, long tick)
        {
            WorldId = worldId;
            CurrentTick = CanonicalTick.FromLong(tick);
        }

        public string WorldId { get; }
        public CanonicalTick CurrentTick { get; }

        public Task<T?> GetAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            if (_collections.TryGetValue(collection, out var docs) &&
                docs.TryGetValue(id, out var value) &&
                value is T typed)
            {
                return Task.FromResult<T?>(typed);
            }
            return Task.FromResult<T?>(default);
        }

        public Task UpsertAsync<T>(string collection, T document, CancellationToken cancellationToken = default)
        {
            if (document is null) throw new ArgumentNullException(nameof(document));

            var id = GetDocumentId(document);
            if (string.IsNullOrEmpty(id))
            {
                throw new InvalidOperationException("Document has no Id property");
            }

            if (!_collections.TryGetValue(collection, out var docs))
            {
                docs = new Dictionary<string, object>();
                _collections[collection] = docs;
            }
            docs[id] = document;
            return Task.CompletedTask;
        }

        public Task DeleteAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            if (_collections.TryGetValue(collection, out var docs))
            {
                docs.Remove(id);
            }
            return Task.CompletedTask;
        }

        private static string? GetDocumentId(object? document)
        {
            if (document is null) return null;
            var idProp = document.GetType().GetProperty("Id");
            return idProp?.GetValue(document) as string;
        }
    }
}
