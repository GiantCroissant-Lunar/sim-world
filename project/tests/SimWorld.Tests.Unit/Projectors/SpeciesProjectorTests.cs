using System;
using Plate.TimeDete.Time.Primitives;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization;
using SimWorld.Projectors;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Projectors;

public sealed class SpeciesProjectorTests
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
            DomainLayer = "Species",
            EntityType = "Species",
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
    public void HandledEventTypes_contains_species_events()
    {
        var projector = new SpeciesProjector();

        Assert.Contains("Speciation", projector.HandledEventTypes);
        Assert.Contains("Mutation", projector.HandledEventTypes);
        Assert.Contains("Extinction", projector.HandledEventTypes);
        Assert.Contains("Migration", projector.HandledEventTypes);
        Assert.Contains("Hybridization", projector.HandledEventTypes);
    }

    [Fact]
    public void DomainLayer_is_Species()
    {
        var projector = new SpeciesProjector();

        Assert.Equal("Species", projector.DomainLayer);
    }

    [Fact]
    public async Task Speciation_creates_new_species()
    {
        var projector = new SpeciesProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        using var payload = JsonDocument.Parse(@"{
            ""parentSpeciesId"": ""species_proto_mammal"",
            ""childSpeciesId"": ""species_wolf"",
            ""mechanism"": ""Allopatric"",
            ""mutationSummary"": ""Developed larger canines"",
            ""primordialName"": ""Wolfkin"",
            ""isIntelligent"": false,
            ""initialPopulation"": 200
        }");
        var evt = CreateEvent("world_1", 1000, "Speciation", "species_wolf", payload);

        await projector.ApplyAsync(evt, context, CancellationToken.None);

        var species = await context.GetAsync<MaterializedSpecies>(
            SpeciesProjector.CollectionName,
            "species_wolf",
            CancellationToken.None);

        Assert.NotNull(species);
        Assert.Equal("species_wolf", species.Id);
        Assert.Equal("Wolfkin", species.PrimordialName);
        Assert.Equal("species_proto_mammal", species.ParentSpeciesId);
        Assert.Equal(SpeciesStatus.Extant, species.Status);
        Assert.Equal(200, species.Population);
        Assert.Equal("Allopatric", species.SpeciationMechanism);
        Assert.Equal("Developed larger canines", species.MutationSummary);
        Assert.False(species.IsIntelligent);
    }

    [Fact]
    public async Task Speciation_updates_parent_child_references()
    {
        var projector = new SpeciesProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        // Create parent species first
        using var parentPayload = JsonDocument.Parse(@"{
            ""childSpeciesId"": ""species_proto_mammal"",
            ""mechanism"": ""Genesis"",
            ""primordialName"": ""ProtoMammal""
        }");
        var parentEvt = CreateEvent("world_1", 500, "Speciation", "species_proto_mammal", parentPayload);
        await projector.ApplyAsync(parentEvt, context, CancellationToken.None);

        // Create child species
        using var childPayload = JsonDocument.Parse(@"{
            ""parentSpeciesId"": ""species_proto_mammal"",
            ""childSpeciesId"": ""species_wolf"",
            ""mechanism"": ""Allopatric"",
            ""primordialName"": ""Wolfkin""
        }");
        var childEvt = CreateEvent("world_1", 1000, "Speciation", "species_wolf", childPayload);
        await projector.ApplyAsync(childEvt, context, CancellationToken.None);

        var parent = await context.GetAsync<MaterializedSpecies>(
            SpeciesProjector.CollectionName,
            "species_proto_mammal",
            CancellationToken.None);

        Assert.NotNull(parent);
        Assert.Contains("species_wolf", parent.ChildSpeciesIds);
    }

    [Fact]
    public async Task Extinction_marks_species_as_extinct()
    {
        var projector = new SpeciesProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        // Create species first
        using var createPayload = JsonDocument.Parse(@"{
            ""childSpeciesId"": ""species_dodo"",
            ""mechanism"": ""Genesis"",
            ""primordialName"": ""Dodo"",
            ""initialPopulation"": 1000
        }");
        var createEvt = CreateEvent("world_1", 500, "Speciation", "species_dodo", createPayload);
        await projector.ApplyAsync(createEvt, context, CancellationToken.None);

        // Now extinction
        using var extinctPayload = JsonDocument.Parse(@"{ ""cause"": ""Overhunting"" }");
        var extinctEvt = CreateEvent("world_1", 1500, "Extinction", "species_dodo", extinctPayload);

        await projector.ApplyAsync(extinctEvt, context, CancellationToken.None);

        var species = await context.GetAsync<MaterializedSpecies>(
            SpeciesProjector.CollectionName,
            "species_dodo",
            CancellationToken.None);

        Assert.NotNull(species);
        Assert.Equal(SpeciesStatus.Extinct, species.Status);
        Assert.Equal(0, species.Population);
        Assert.NotNull(species.ExtinctionTick);
        Assert.Equal(1500, species.ExtinctionTick.Value.Value);
        Assert.Equal("Overhunting", species.ExtinctionCause);
    }

    [Fact]
    public async Task Migration_adds_biome_adaptation()
    {
        var projector = new SpeciesProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        // Create species first
        using var createPayload = JsonDocument.Parse(@"{
            ""childSpeciesId"": ""species_bear"",
            ""mechanism"": ""Genesis"",
            ""primordialName"": ""Bear""
        }");
        var createEvt = CreateEvent("world_1", 500, "Speciation", "species_bear", createPayload);
        await projector.ApplyAsync(createEvt, context, CancellationToken.None);

        // Migration to new biome
        using var migratePayload = JsonDocument.Parse(@"{ ""targetBiome"": ""Tundra"" }");
        var migrateEvt = CreateEvent("world_1", 1000, "Migration", "species_bear", migratePayload);

        await projector.ApplyAsync(migrateEvt, context, CancellationToken.None);

        var species = await context.GetAsync<MaterializedSpecies>(
            SpeciesProjector.CollectionName,
            "species_bear",
            CancellationToken.None);

        Assert.NotNull(species);
        Assert.Contains("Tundra", species.BiomeAdaptations);
    }

    [Fact]
    public async Task ApplyAsync_throws_on_null_event()
    {
        var projector = new SpeciesProjector();
        var context = new InMemoryProjectionContext("world_1", 0);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => projector.ApplyAsync(null!, context, CancellationToken.None));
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
